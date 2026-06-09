FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src
COPY services/review-service/src/ services/review-service/src/
RUN dotnet restore services/review-service/src/TrueMarket.Review.Api/TrueMarket.Review.Api.csproj
RUN dotnet publish services/review-service/src/TrueMarket.Review.Api/TrueMarket.Review.Api.csproj -c Release -o /app/publish --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS runtime
WORKDIR /app
RUN addgroup --system appgroup && adduser --system --ingroup appgroup appuser
USER appuser
COPY --from=build /app/publish .
ENV ASPNETCORE_URLS=http://+:8080
EXPOSE 8080
ENTRYPOINT ["dotnet", "TrueMarket.Review.Api.dll"]
