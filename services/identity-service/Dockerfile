FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src

COPY services/identity-service/src/TrueMarket.Identity.Infrastructure/TrueMarket.Identity.Infrastructure.csproj services/identity-service/src/TrueMarket.Identity.Infrastructure/
COPY services/identity-service/src/TrueMarket.Identity.Application/TrueMarket.Identity.Application.csproj services/identity-service/src/TrueMarket.Identity.Application/
COPY services/identity-service/src/TrueMarket.Identity.Api/TrueMarket.Identity.Api.csproj services/identity-service/src/TrueMarket.Identity.Api/

RUN dotnet restore services/identity-service/src/TrueMarket.Identity.Api/TrueMarket.Identity.Api.csproj

COPY services/identity-service/src/ services/identity-service/src/

RUN dotnet publish services/identity-service/src/TrueMarket.Identity.Api/TrueMarket.Identity.Api.csproj -c Release -o /app/publish --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS runtime
WORKDIR /app
RUN addgroup --system appgroup && adduser --system --ingroup appgroup appuser
USER appuser
COPY --from=build /app/publish .
ENV ASPNETCORE_URLS=http://+:8080
EXPOSE 8080
ENTRYPOINT ["dotnet", "TrueMarket.Identity.Api.dll"]
