# ── Build stage ────────────────────────────────────────────────────────────────
FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src

# Copy project files first for layer caching
COPY shared/TrueMarket.Contracts/TrueMarket.Contracts.csproj /shared/TrueMarket.Contracts/
COPY shared/TrueMarket.Infrastructure/TrueMarket.Infrastructure.csproj /shared/TrueMarket.Infrastructure/
COPY services/order-service/src/TrueMarket.Order.Domain/TrueMarket.Order.Domain.csproj services/order-service/src/TrueMarket.Order.Domain/
COPY services/order-service/src/TrueMarket.Order.Application/TrueMarket.Order.Application.csproj services/order-service/src/TrueMarket.Order.Application/
COPY services/order-service/src/TrueMarket.Order.Infrastructure/TrueMarket.Order.Infrastructure.csproj services/order-service/src/TrueMarket.Order.Infrastructure/
COPY services/order-service/src/TrueMarket.Order.Api/TrueMarket.Order.Api.csproj services/order-service/src/TrueMarket.Order.Api/

# Restore
RUN dotnet restore services/order-service/src/TrueMarket.Order.Api/TrueMarket.Order.Api.csproj

# Copy everything else
COPY shared/ /shared/
COPY services/order-service/src/ services/order-service/src/

# Build & publish
RUN dotnet publish services/order-service/src/TrueMarket.Order.Api/TrueMarket.Order.Api.csproj \
    -c Release \
    -o /app/publish \
    --no-restore

# ── Runtime stage ──────────────────────────────────────────────────────────────
FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS runtime
WORKDIR /app

# Security: run as non-root
RUN apt-get update && apt-get install -y --no-install-recommends curl && rm -rf /var/lib/apt/lists/*
RUN addgroup --system appgroup && adduser --system --ingroup appgroup appuser
USER appuser

COPY --from=build /app/publish .

ENV ASPNETCORE_URLS=http://+:8080
ENV ASPNETCORE_ENVIRONMENT=Production
ENV DOTNET_RUNNING_IN_CONTAINER=true

EXPOSE 8080

HEALTHCHECK --interval=30s --timeout=10s --start-period=60s --retries=3 \
    CMD curl -f http://localhost:8080/health/live || exit 1

ENTRYPOINT ["dotnet", "TrueMarket.Order.Api.dll"]
