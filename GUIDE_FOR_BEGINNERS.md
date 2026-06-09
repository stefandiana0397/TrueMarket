# TrueMarketplace — Beginner's Guide

This guide explains the project from the ground up. No prior knowledge of microservices, AWS, or Domain-Driven Design is assumed.

---

## Table of Contents

1. [What is this project?](#1-what-is-this-project)
2. [The Big Picture — How the pieces connect](#2-the-big-picture)
3. [Microservices — what they are and why we use them](#3-microservices)
4. [Clean Architecture — how each service is structured inside](#4-clean-architecture)
5. [Domain-Driven Design (DDD) concepts](#5-domain-driven-design-ddd)
6. [CQRS — separating reads from writes](#6-cqrs)
7. [Event-Driven Communication — Kafka](#7-event-driven-communication-kafka)
8. [The AWS infrastructure](#8-the-aws-infrastructure)
9. [The Frontend](#9-the-frontend)
10. [Local development with Docker Compose](#10-local-development-with-docker-compose)
11. [CI/CD — how code gets deployed](#11-cicd)
12. [Glossary — quick reference for every term](#12-glossary)

---

## 1. What is this project?

**TrueMarketplace** is an online marketplace (like Amazon or Etsy) where buyers can browse products, place orders, pay, and get their items shipped. Sellers can list products and track their analytics.

It is built as a **cloud-native** application, meaning it is designed to run on Amazon Web Services (AWS) and takes advantage of managed AWS services (databases, queues, auth, etc.) instead of managing those things manually.

---

## 2. The Big Picture

```
Browser (React SPA)
       │
       ▼
   AWS CloudFront  ◄── serves the frontend files from S3
       │
       ▼
  AWS API Gateway  ◄── single entry point for all API calls
       │  (JWT checked by Lambda Authorizer)
       │
   ┌───┴────────────────────────────────────────────┐
   │                                                │
   ▼                                                ▼
identity-service   catalog-service   order-service  …(other services)
   │                    │                 │
   ▼                    ▼                 ▼
PostgreSQL          PostgreSQL        PostgreSQL   ◄── each service owns its own DB
                  + OpenSearch
                                          │
                                          ▼
                                  Amazon MSK (Kafka)  ◄── services talk to each other via events
                                          │
                          ┌───────────────┼──────────────┐
                          ▼               ▼              ▼
                  inventory-service  payment-service  notification-service …
```

The key ideas:
- The **browser** only talks to the API Gateway.
- The API Gateway routes requests to the right service.
- Services **never call each other directly**. Instead they publish *events* to Kafka and other services react to those events.
- Each service has its **own database** — no shared database.

---

## 3. Microservices

### What is a monolith?
A traditional application puts everything in one big codebase and one process. Every feature (login, catalog, orders, payments) lives together.

### What is a microservice?
A microservice is a **small, independent program** that owns exactly one business capability. This project has nine of them:

| Service | Port | What it does |
|---|---|---|
| `identity-service` | 5001 | Login, registration — delegates to AWS Cognito |
| `catalog-service` | 5002 | Product listings and search (uses OpenSearch) |
| `inventory-service` | 5003 | Tracks stock levels; uses Redis to prevent overselling |
| `order-service` | 5004 | Creates and manages the order lifecycle |
| `payment-service` | 5005 | Charges buyers via Stripe; handles webhooks |
| `fulfillment-service` | 5006 | Creates shipments via UPS |
| `notification-service` | 5007 | Sends confirmation/failure emails via Amazon SES |
| `review-service` | 5008 | Stores and retrieves product reviews |
| `analytics-service` | 5009 | Seller dashboard; persists events to S3 |

### Why microservices?
- **Independent deployability** — you can update `payment-service` without touching `catalog-service`.
- **Independent scaling** — if search is slow, scale only `catalog-service`.
- **Fault isolation** — a crash in `notification-service` does not take down the whole site.

### The trade-off
More moving parts. Running the whole system locally requires Docker and all nine services, which is why `docker-compose.yml` exists.

---

## 4. Clean Architecture

Every service follows the same four-layer structure. Using `order-service` as the example:

```
order-service/src/
├── TrueMarket.Order.Domain/          ← Layer 1: pure business rules, no dependencies
├── TrueMarket.Order.Application/     ← Layer 2: use-case logic (commands/queries/handlers)
├── TrueMarket.Order.Infrastructure/  ← Layer 3: database, Kafka, external APIs
└── TrueMarket.Order.Api/             ← Layer 4: HTTP endpoints
```

### The dependency rule
Inner layers know nothing about outer layers. The arrows always point inward:

```
Api → Application → Domain
Infrastructure → Application → Domain
```

`Domain` has zero external dependencies. It is plain C# with business rules only.

### Why does this matter?
You can test `Domain` and `Application` without a real database or HTTP server. The infrastructure is "pluggable" — swap PostgreSQL for a different database and only `Infrastructure` changes.

---

## 5. Domain-Driven Design (DDD)

DDD is a way of modeling software that mirrors the real-world business. Here are the concepts used in this project:

### Aggregate

An **aggregate** is a cluster of objects treated as a single unit. All changes go through the aggregate's root object.

Example: `Order` is an aggregate root. It contains `OrderItem` objects. You never add an item directly — you always call a method on `Order`:

```
// WRONG — bypasses business rules
order.Items.Add(new OrderItem(...));

// RIGHT — Order controls its own state
var result = Order.Place(buyerId, items, address);
```

File: [services/order-service/src/TrueMarket.Order.Domain/Aggregates/Order.cs](services/order-service/src/TrueMarket.Order.Domain/Aggregates/Order.cs)

### Value Object

A **value object** has no identity — two instances with the same data are considered equal. It is immutable.

Example: `Money` — `Money(10.00, "USD")` and `Money(10.00, "USD")` are the same thing.

```csharp
// Money is a record (immutable value type)
public sealed record Money(decimal Amount, string Currency)
```

File: [services/order-service/src/TrueMarket.Order.Domain/ValueObjects/Money.cs](services/order-service/src/TrueMarket.Order.Domain/ValueObjects/Money.cs)

Compare this to an `Order` entity — two orders with the same items are still different orders because they have different `Id` values.

### Domain Event

Something important that **happened** inside the domain. Past tense. Domain events are raised *inside* the aggregate and dispatched to other parts of the system after the database transaction commits.

Examples raised by `Order`:
- `OrderPlacedDomainEvent` — buyer placed an order
- `OrderConfirmedDomainEvent` — payment succeeded
- `OrderCancelledDomainEvent` — order was cancelled

These are internal (within one service). The equivalent *integration events* that cross service boundaries live in `shared/TrueMarket.Contracts/Events/`.

### AggregateRoot base class

Every aggregate inherits from `AggregateRoot`, which provides:
- `Id` — a unique `Guid`
- `Version` — an incrementing number used for optimistic concurrency
- `DomainEvents` — the list of events raised during the current operation

File: [services/order-service/src/TrueMarket.Order.Domain/Common/AggregateRoot.cs](services/order-service/src/TrueMarket.Order.Domain/Common/AggregateRoot.cs)

### Result pattern

Instead of throwing exceptions for predictable failures, methods return a `Result` object:

```csharp
var result = Order.Place(buyerId, items, address);
if (!result.IsSuccess)
    return BadRequest(result.Error);
var order = result.Value;
```

This makes the happy path and error path explicit and easy to follow.

---

## 6. CQRS

**CQRS** stands for *Command Query Responsibility Segregation*. The idea: separate the code that **changes** data from the code that **reads** data.

| Type | What it does | Returns |
|---|---|---|
| **Command** | Changes state (place order, cancel order) | success/failure |
| **Query** | Reads state (get order, list orders) | data |

### MediatR

Commands and queries are handled via **MediatR** — a library that acts as an in-process message bus. Instead of calling a service class directly, you send a message:

```csharp
// In the HTTP endpoint:
var result = await mediator.Send(new PlaceOrderCommand(buyerId, items, address));
```

MediatR finds the matching handler automatically:

```csharp
// In Application layer:
public class PlaceOrderCommandHandler : IRequestHandler<PlaceOrderCommand, PlaceOrderResult>
{
    public async Task<PlaceOrderResult> Handle(PlaceOrderCommand request, CancellationToken ct) { ... }
}
```

Benefits:
- Endpoints stay thin (no business logic).
- Handlers are easy to test in isolation.
- You can add cross-cutting behaviours (logging, validation) via MediatR pipeline behaviours without touching handlers.

Files to explore:
- [services/order-service/src/TrueMarket.Order.Application/Commands/](services/order-service/src/TrueMarket.Order.Application/Commands/)
- [services/order-service/src/TrueMarket.Order.Application/Queries/](services/order-service/src/TrueMarket.Order.Application/Queries/)

---

## 7. Event-Driven Communication (Kafka)

### The problem
If `order-service` called `payment-service` directly (HTTP), it would be tightly coupled — if `payment-service` is down, the order fails. Also, `order-service` would need to know the address of every downstream service.

### The solution: events on a message bus
`order-service` publishes an `OrderPlacedEvent` to Kafka and forgets about it. Any service that cares (inventory, payment, notification) subscribes to that topic and reacts independently.

```
order-service  ──publishes──►  Kafka topic: order-placed
                                     │
                    ┌────────────────┼────────────────┐
                    ▼                ▼                 ▼
           inventory-service  payment-service  notification-service
           (reserves stock)   (charges card)   (sends email)
```

### Amazon MSK
In production, Kafka runs as **Amazon MSK** (Managed Streaming for Kafka) — a fully managed Kafka service so you don't need to operate Kafka clusters yourself.

In local development, Kafka runs as a Docker container.

### MassTransit
Services don't use the raw Kafka client. They use **MassTransit**, a library that wraps Kafka (and other transports) and provides:
- Automatic serialization of C# records to/from JSON
- Consumer registration and retry policies
- Outbox pattern support (ensures events are published only after the DB transaction commits)

### Integration Events (shared contracts)
The event types that cross service boundaries are defined in `shared/TrueMarket.Contracts`. Every service that produces or consumes an event references this shared library:

- [shared/TrueMarket.Contracts/Events/OrderEvents.cs](shared/TrueMarket.Contracts/Events/OrderEvents.cs)
- [shared/TrueMarket.Contracts/Events/PaymentEvents.cs](shared/TrueMarket.Contracts/Events/PaymentEvents.cs)
- [shared/TrueMarket.Contracts/Events/InventoryEvents.cs](shared/TrueMarket.Contracts/Events/InventoryEvents.cs)

### The full order flow, step by step

```
1. Buyer submits order (HTTP POST → order-service)
2. order-service saves Order{Status=Pending} to its DB
3. order-service publishes OrderPlacedEvent to Kafka

4. inventory-service consumes OrderPlacedEvent
   → reserves stock
   → publishes InventoryReservedEvent

5. payment-service consumes OrderPlacedEvent
   → charges Stripe
   → on success: publishes PaymentSucceededEvent
   → on failure: publishes PaymentFailedEvent

6a. order-service consumes PaymentSucceededEvent
    → updates Order{Status=Confirmed}
    → publishes OrderConfirmedEvent

6b. fulfillment-service consumes OrderConfirmedEvent
    → creates UPS shipment
    → publishes ShipmentCreatedEvent

6c. notification-service consumes OrderConfirmedEvent
    → sends confirmation email via SES

7. (if payment failed)
   inventory-service consumes PaymentFailedEvent → releases stock
   notification-service consumes PaymentFailedEvent → sends failure email
```

---

## 8. The AWS Infrastructure

Infrastructure is defined as code using **Terraform** in the `infra/` directory. This means the entire cloud setup can be recreated from text files.

### Key AWS services used

| AWS Service | What it is | Used for |
|---|---|---|
| **ECS Fargate** | Run Docker containers without managing servers | Runs all 9 microservices |
| **ECR** | Container image registry (like Docker Hub, but AWS) | Stores Docker images built by CI/CD |
| **API Gateway** | Managed HTTP gateway | Single entry point; routes to services |
| **Lambda** | Run a small function without a server | JWT authorizer — validates tokens before requests reach services |
| **Cognito** | Managed user authentication | Login, signup, token issuance |
| **Aurora PostgreSQL** | Managed PostgreSQL that auto-scales | One database cluster per service |
| **ElastiCache (Redis)** | Managed in-memory cache | Inventory atomic locks to prevent overselling |
| **MSK (Kafka)** | Managed Kafka | Event streaming between services |
| **OpenSearch** | Managed Elasticsearch | Full-text product search in catalog-service |
| **S3** | Object storage | Frontend static files; analytics event store |
| **CloudFront** | CDN — delivers content from servers close to the user | Serves the React frontend globally |
| **SES** | Email sending service | Notification emails to buyers/sellers |
| **Secrets Manager** | Stores secrets (DB passwords, API keys) securely | All service secrets at startup |
| **X-Ray** | Distributed tracing | Track a request as it flows across services |
| **CloudWatch** | Logs and metrics | Centralized logging (via Serilog) |

### Terraform modules
Each AWS resource type has a reusable module:

```
infra/modules/
├── vpc/           ← Virtual Private Cloud (private network)
├── ecs-service/   ← Fargate task + service definition
├── rds-aurora/    ← PostgreSQL database
├── msk/           ← Kafka cluster
├── cognito/       ← User pool + client
├── api-gateway/   ← HTTP API routing
├── cloudfront/    ← CDN distribution
└── monitoring/    ← CloudWatch dashboards and alarms
```

Environments (`infra/environments/prod`, `infra/environments/staging`) compose these modules with different variable values (instance sizes, replica counts, etc.).

---

## 9. The Frontend

A **React + TypeScript** single-page application (SPA) built with **Vite**.

```
frontend/src/
├── pages/          ← Full pages: Login, Orders list, Order detail, Create order, Stats
├── components/     ← Reusable UI pieces: Navbar, OrderCard, StatusBadge, StatusTimeline
├── api/            ← Functions that call the backend HTTP endpoints
├── auth/           ← AuthContext — stores the logged-in user and Cognito tokens
├── hooks/          ← Custom React hooks (e.g. useEventLog for live updates)
├── store/          ← State management
└── types/          ← TypeScript type definitions shared across the app
```

**Tailwind CSS** is used for styling — utility classes applied directly in JSX instead of separate CSS files.

The frontend authenticates with **Amazon Cognito**. After login, Cognito issues a JWT token. The frontend attaches this token to every API request. The Lambda Authorizer at the API Gateway verifies the token before any service sees the request.

---

## 10. Local Development with Docker Compose

`docker-compose.yml` starts the entire system on your laptop. It defines:

**Infrastructure containers:**
- `kafka` — the message bus
- `kafka-ui` — a web UI to inspect Kafka topics (http://localhost:8080)
- `redis` — in-memory cache for inventory locks
- `localstack` — emulates AWS services (S3, SES, Cognito, Secrets Manager) locally
- `opensearch` — product search engine

**One PostgreSQL container per service** (7 total) so each service has its own isolated database.

**All 9 service containers** + the frontend container.

### Starting everything
```bash
docker-compose up -d
```

### Useful local URLs
| URL | What you see |
|---|---|
| http://localhost:5173 | Frontend (React app) |
| http://localhost:8080 | Kafka UI — inspect messages on topics |
| http://localhost:4566 | LocalStack — local AWS emulator |
| http://localhost:5004 | order-service API directly |
| http://localhost:9200 | OpenSearch |

### Running a single service without Docker
```bash
cd services/order-service
dotnet run --project src/TrueMarket.Order.Api
```
The service reads its config from environment variables or `appsettings.Development.json`.

---

## 11. CI/CD

Every push to `main` triggers **GitHub Actions** workflows (`.github/workflows/`):

| Workflow | Trigger | What it does |
|---|---|---|
| `service-ci.yml` | Push to any branch | Builds and tests each changed service |
| `service-deploy.yml` | Push to `main` | Detects which service changed → builds Docker image → pushes to ECR → updates ECS task → rolling deploy |
| `frontend-deploy.yml` | Push to `main` (frontend changes) | Builds React app → uploads to S3 → invalidates CloudFront cache |
| `infra-deploy.yml` | Manual trigger | Runs `terraform apply` for infrastructure changes |

### Rolling deployment
When a new version of `order-service` is deployed, ECS starts new containers with the new image while old containers are still running. Only when the new containers pass health checks does ECS drain and stop the old ones. This means **zero downtime** during deployments.

---

## 12. Glossary

| Term | Plain-English definition |
|---|---|
| **Aggregate** | A cluster of domain objects (e.g. Order + OrderItems) that are changed together as a unit. Changes go through the root. |
| **Aggregate Root** | The entry point of an aggregate. All external code interacts only with this object. |
| **Aurora PostgreSQL** | AWS's serverless-capable managed PostgreSQL — scales capacity automatically. |
| **Clean Architecture** | A layered project structure where inner layers (Domain, Application) don't depend on outer layers (Infrastructure, API). |
| **CloudFront** | AWS CDN. Caches and delivers static files from servers near the user for fast load times. |
| **Cognito** | AWS managed authentication. Handles user sign-up, login, password reset, and issues JWT tokens. |
| **Command** | An instruction to change state (PlaceOrderCommand). Part of CQRS. |
| **CQRS** | Command Query Responsibility Segregation. Separate classes handle writes (commands) vs reads (queries). |
| **Domain Event** | A record of something that happened inside the domain (OrderPlacedDomainEvent). Internal to one service. |
| **ECS Fargate** | AWS serverless container runtime. You provide a Docker image; AWS runs it without you managing servers. |
| **ECR** | AWS Elastic Container Registry. Stores Docker images, like Docker Hub but private and integrated with AWS. |
| **Entity** | An object with a unique identity (Id). Two entities with the same data are still different if their Id differs. |
| **Event-Driven Architecture** | Services communicate by publishing and consuming events rather than calling each other directly. |
| **Integration Event** | An event that crosses service boundaries via Kafka. Defined in the shared `TrueMarket.Contracts` library. |
| **JWT** | JSON Web Token. A signed token issued by Cognito after login. Services use it to identify the caller. |
| **Kafka** | A distributed message broker. Producers publish messages to topics; consumers read them independently. |
| **Lambda** | AWS serverless function. Runs a small piece of code on demand without a persistent server. Used here as the API Gateway JWT authorizer. |
| **LocalStack** | A tool that emulates AWS services on your local machine for development. |
| **MassTransit** | A .NET library that wraps Kafka (and other transports) with a higher-level consumer/publisher API. |
| **MediatR** | A .NET in-process message bus. Used to dispatch Commands and Queries to their handlers. |
| **Microservice** | A small, independently deployable program that owns one business capability and its own database. |
| **MSK** | Amazon Managed Streaming for Apache Kafka. AWS-managed Kafka cluster. |
| **OpenSearch** | A search engine (derived from Elasticsearch). Used by catalog-service for full-text product search. |
| **OpenTelemetry** | A standard for collecting traces, metrics, and logs. Used here with AWS X-Ray for distributed tracing. |
| **Outbox Pattern** | A technique to guarantee an event is published after (and only after) the database transaction commits. |
| **Query** | A request to read data without changing it (GetOrderQuery). Part of CQRS. |
| **Redis** | An in-memory key-value store. Used by inventory-service for atomic stock reservation locks. |
| **Result Pattern** | Returning a Result object instead of throwing exceptions for expected failures. |
| **S3** | AWS Simple Storage Service. Stores files (frontend build output, analytics events). |
| **Serilog** | A .NET structured logging library. Logs are sent to CloudWatch in JSON format. |
| **SES** | AWS Simple Email Service. Sends transactional emails (order confirmation, payment failure). |
| **Terraform** | Infrastructure-as-Code tool. Defines AWS resources in `.tf` files and applies them. |
| **Value Object** | An immutable object identified by its data, not an Id. Money(10, "USD") == Money(10, "USD"). |
| **VPC** | Virtual Private Cloud. A private network inside AWS. Services run inside it and are not directly reachable from the internet. |
| **X-Ray** | AWS distributed tracing service. Lets you see the full path of a request across multiple services. |
