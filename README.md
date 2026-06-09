# TrueMarketplace

A cloud-native B2C marketplace built on C# / .NET 8 microservices, deployed on AWS ECS Fargate with Amazon MSK (Kafka) for event streaming.

## Architecture

### Microservices

| Service | Port | Responsibility |
|---------|------|----------------|
| identity-service | 5001 | Authentication via AWS Cognito |
| catalog-service | 5002 | Product listings, OpenSearch |
| inventory-service | 5003 | Stock tracking, Redis atomic locks |
| order-service | 5004 | Order lifecycle, CQRS |
| payment-service | 5005 | Stripe payments, webhook handling |
| fulfillment-service | 5006 | Shipment creation via UPS |
| notification-service | 5007 | Email via Amazon SES |
| review-service | 5008 | Product reviews |
| analytics-service | 5009 | Seller dashboard, S3 event store |

### Technology Stack

- **Runtime**: .NET 8, C# 12
- **Architecture**: Clean Architecture + CQRS (MediatR)
- **Messaging**: Amazon MSK (Kafka) via MassTransit
- **Database**: Aurora PostgreSQL Serverless v2 (per service)
- **Cache**: Amazon ElastiCache (Redis)
- **Search**: Amazon OpenSearch Service
- **Auth**: Amazon Cognito + JWT
- **Storage**: Amazon S3
- **Email**: Amazon SES
- **Secrets**: AWS Secrets Manager
- **Tracing**: AWS X-Ray + OpenTelemetry
- **Logging**: Serilog → CloudWatch Logs
- **IaC**: Terraform
- **CI/CD**: GitHub Actions → ECR → ECS Fargate

## Event Flow

```
Buyer places order
  → OrderPlacedEvent (Kafka)
    → InventoryService reserves stock → InventoryReservedEvent
    → PaymentService charges card
      → PaymentSucceededEvent → OrderService confirms order → OrderConfirmedEvent
                                                              → FulfillmentService creates shipment → ShipmentCreatedEvent
                                                              → NotificationService sends confirmation email
      → PaymentFailedEvent → InventoryService releases stock
                           → NotificationService sends failure email
```

## Local Development

### Prerequisites

- Docker Desktop
- .NET 8 SDK
- Node.js 20+

### Start all services

```bash
docker-compose up -d
```

Services will be available at:
- API Gateway: http://localhost:4566 (LocalStack)
- Kafka UI: http://localhost:8080
- Frontend: http://localhost:5173

### Run individual service

```bash
cd services/order-service
dotnet run --project src/TrueMarket.Order.Api
```

### Run tests

```bash
cd services/order-service
dotnet test
```

### Frontend development

```bash
cd frontend
npm install
npm run dev
```

## Deployment

### Bootstrap infrastructure

```bash
cd infra/environments/prod
terraform init
terraform plan -var-file=terraform.tfvars
terraform apply -var-file=terraform.tfvars
```

### Deploy a service

Push to `main` branch triggers GitHub Actions which:
1. Detects changed service via path filter
2. Builds Docker image and pushes to ECR
3. Updates ECS task definition
4. Performs rolling deployment

## Project Structure

```
truemarketplace/
├── shared/                    # Shared libraries
│   ├── TrueMarket.Contracts/  # Event contracts (Kafka messages)
│   └── TrueMarket.Infrastructure/ # Cross-cutting concerns
├── services/                  # Microservices
│   ├── order-service/         # Fully implemented reference service
│   ├── catalog-service/
│   ├── inventory-service/
│   ├── payment-service/
│   ├── fulfillment-service/
│   ├── notification-service/
│   ├── review-service/
│   ├── identity-service/
│   └── analytics-service/
├── lambda/
│   └── authorizer/            # API Gateway JWT authorizer
├── frontend/                  # React + TypeScript SPA
└── infra/                     # Terraform IaC
    ├── modules/               # Reusable Terraform modules
    └── environments/          # Environment-specific configs
```
