FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src
COPY shared/TrueMarket.Contracts/TrueMarket.Contracts.csproj /shared/TrueMarket.Contracts/
COPY shared/TrueMarket.Infrastructure/TrueMarket.Infrastructure.csproj /shared/TrueMarket.Infrastructure/
COPY services/inventory-service/src/TrueMarket.Inventory.Domain/TrueMarket.Inventory.Domain.csproj services/inventory-service/src/TrueMarket.Inventory.Domain/
COPY services/inventory-service/src/TrueMarket.Inventory.Application/TrueMarket.Inventory.Application.csproj services/inventory-service/src/TrueMarket.Inventory.Application/
COPY services/inventory-service/src/TrueMarket.Inventory.Infrastructure/TrueMarket.Inventory.Infrastructure.csproj services/inventory-service/src/TrueMarket.Inventory.Infrastructure/
COPY services/inventory-service/src/TrueMarket.Inventory.Api/TrueMarket.Inventory.Api.csproj services/inventory-service/src/TrueMarket.Inventory.Api/
RUN dotnet restore services/inventory-service/src/TrueMarket.Inventory.Api/TrueMarket.Inventory.Api.csproj
COPY shared/ /shared/
COPY services/inventory-service/src/ services/inventory-service/src/
RUN dotnet publish services/inventory-service/src/TrueMarket.Inventory.Api/TrueMarket.Inventory.Api.csproj -c Release -o /app/publish --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS runtime
WORKDIR /app
RUN addgroup --system appgroup && adduser --system --ingroup appgroup appuser
USER appuser
COPY --from=build /app/publish .
ENV ASPNETCORE_URLS=http://+:8080
EXPOSE 8080
ENTRYPOINT ["dotnet", "TrueMarket.Inventory.Api.dll"]
