FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src
COPY shared/TrueMarket.Contracts/TrueMarket.Contracts.csproj /shared/TrueMarket.Contracts/
COPY services/fulfillment-service/src/TrueMarket.Fulfillment.Domain/TrueMarket.Fulfillment.Domain.csproj services/fulfillment-service/src/TrueMarket.Fulfillment.Domain/
COPY services/fulfillment-service/src/TrueMarket.Fulfillment.Application/TrueMarket.Fulfillment.Application.csproj services/fulfillment-service/src/TrueMarket.Fulfillment.Application/
COPY services/fulfillment-service/src/TrueMarket.Fulfillment.Infrastructure/TrueMarket.Fulfillment.Infrastructure.csproj services/fulfillment-service/src/TrueMarket.Fulfillment.Infrastructure/
COPY services/fulfillment-service/src/TrueMarket.Fulfillment.Api/TrueMarket.Fulfillment.Api.csproj services/fulfillment-service/src/TrueMarket.Fulfillment.Api/
RUN dotnet restore services/fulfillment-service/src/TrueMarket.Fulfillment.Api/TrueMarket.Fulfillment.Api.csproj
COPY shared/ /shared/
COPY services/fulfillment-service/src/ services/fulfillment-service/src/
RUN dotnet publish services/fulfillment-service/src/TrueMarket.Fulfillment.Api/TrueMarket.Fulfillment.Api.csproj -c Release -o /app/publish --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS runtime
WORKDIR /app
RUN addgroup --system appgroup && adduser --system --ingroup appgroup appuser
USER appuser
COPY --from=build /app/publish .
ENV ASPNETCORE_URLS=http://+:8080
EXPOSE 8080
ENTRYPOINT ["dotnet", "TrueMarket.Fulfillment.Api.dll"]
