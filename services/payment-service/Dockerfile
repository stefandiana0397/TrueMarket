FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src
COPY shared/TrueMarket.Contracts/TrueMarket.Contracts.csproj /shared/TrueMarket.Contracts/
COPY services/payment-service/src/TrueMarket.Payment.Domain/TrueMarket.Payment.Domain.csproj services/payment-service/src/TrueMarket.Payment.Domain/
COPY services/payment-service/src/TrueMarket.Payment.Application/TrueMarket.Payment.Application.csproj services/payment-service/src/TrueMarket.Payment.Application/
COPY services/payment-service/src/TrueMarket.Payment.Infrastructure/TrueMarket.Payment.Infrastructure.csproj services/payment-service/src/TrueMarket.Payment.Infrastructure/
COPY services/payment-service/src/TrueMarket.Payment.Api/TrueMarket.Payment.Api.csproj services/payment-service/src/TrueMarket.Payment.Api/
RUN dotnet restore services/payment-service/src/TrueMarket.Payment.Api/TrueMarket.Payment.Api.csproj
COPY shared/ /shared/
COPY services/payment-service/src/ services/payment-service/src/
RUN dotnet publish services/payment-service/src/TrueMarket.Payment.Api/TrueMarket.Payment.Api.csproj -c Release -o /app/publish --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS runtime
WORKDIR /app
RUN addgroup --system appgroup && adduser --system --ingroup appgroup appuser
USER appuser
COPY --from=build /app/publish .
ENV ASPNETCORE_URLS=http://+:8080
EXPOSE 8080
ENTRYPOINT ["dotnet", "TrueMarket.Payment.Api.dll"]
