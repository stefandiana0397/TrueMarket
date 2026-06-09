FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src

COPY shared/TrueMarket.Contracts/TrueMarket.Contracts.csproj /shared/TrueMarket.Contracts/
COPY shared/TrueMarket.Infrastructure/TrueMarket.Infrastructure.csproj /shared/TrueMarket.Infrastructure/
COPY services/catalog-service/src/TrueMarket.Catalog.Domain/TrueMarket.Catalog.Domain.csproj services/catalog-service/src/TrueMarket.Catalog.Domain/
COPY services/catalog-service/src/TrueMarket.Catalog.Application/TrueMarket.Catalog.Application.csproj services/catalog-service/src/TrueMarket.Catalog.Application/
COPY services/catalog-service/src/TrueMarket.Catalog.Infrastructure/TrueMarket.Catalog.Infrastructure.csproj services/catalog-service/src/TrueMarket.Catalog.Infrastructure/
COPY services/catalog-service/src/TrueMarket.Catalog.Api/TrueMarket.Catalog.Api.csproj services/catalog-service/src/TrueMarket.Catalog.Api/

RUN dotnet restore services/catalog-service/src/TrueMarket.Catalog.Api/TrueMarket.Catalog.Api.csproj

COPY shared/ /shared/
COPY services/catalog-service/src/ services/catalog-service/src/

RUN dotnet publish services/catalog-service/src/TrueMarket.Catalog.Api/TrueMarket.Catalog.Api.csproj \
    -c Release -o /app/publish --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS runtime
WORKDIR /app
RUN apt-get update && apt-get install -y --no-install-recommends curl && rm -rf /var/lib/apt/lists/*
RUN addgroup --system appgroup && adduser --system --ingroup appgroup appuser
USER appuser
COPY --from=build /app/publish .
ENV ASPNETCORE_URLS=http://+:8080
EXPOSE 8080
HEALTHCHECK --interval=30s --timeout=10s --start-period=60s --retries=3 \
    CMD curl -f http://localhost:8080/health/live || exit 1
ENTRYPOINT ["dotnet", "TrueMarket.Catalog.Api.dll"]
