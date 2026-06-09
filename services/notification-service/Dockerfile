FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src
COPY shared/TrueMarket.Contracts/TrueMarket.Contracts.csproj /shared/TrueMarket.Contracts/
COPY services/notification-service/src/TrueMarket.Notification.Infrastructure/TrueMarket.Notification.Infrastructure.csproj services/notification-service/src/TrueMarket.Notification.Infrastructure/
COPY services/notification-service/src/TrueMarket.Notification.Application/TrueMarket.Notification.Application.csproj services/notification-service/src/TrueMarket.Notification.Application/
COPY services/notification-service/src/TrueMarket.Notification.Api/TrueMarket.Notification.Api.csproj services/notification-service/src/TrueMarket.Notification.Api/
RUN dotnet restore services/notification-service/src/TrueMarket.Notification.Api/TrueMarket.Notification.Api.csproj
COPY shared/ /shared/
COPY services/notification-service/src/ services/notification-service/src/
RUN dotnet publish services/notification-service/src/TrueMarket.Notification.Api/TrueMarket.Notification.Api.csproj -c Release -o /app/publish --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS runtime
WORKDIR /app
RUN addgroup --system appgroup && adduser --system --ingroup appgroup appuser
USER appuser
COPY --from=build /app/publish .
ENV ASPNETCORE_URLS=http://+:8080
EXPOSE 8080
ENTRYPOINT ["dotnet", "TrueMarket.Notification.Api.dll"]
