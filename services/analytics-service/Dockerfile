FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src
COPY shared/TrueMarket.Contracts/TrueMarket.Contracts.csproj /shared/TrueMarket.Contracts/
COPY services/analytics-service/src/ services/analytics-service/src/
RUN dotnet restore services/analytics-service/src/TrueMarket.Analytics.Api/TrueMarket.Analytics.Api.csproj
COPY shared/ /shared/
RUN dotnet publish services/analytics-service/src/TrueMarket.Analytics.Api/TrueMarket.Analytics.Api.csproj -c Release -o /app/publish --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS runtime
WORKDIR /app
RUN addgroup --system appgroup && adduser --system --ingroup appgroup appuser
USER appuser
COPY --from=build /app/publish .
ENV ASPNETCORE_URLS=http://+:8080
EXPOSE 8080
ENTRYPOINT ["dotnet", "TrueMarket.Analytics.Api.dll"]
