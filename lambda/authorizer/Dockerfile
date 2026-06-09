FROM public.ecr.aws/lambda/dotnet:8 AS build

WORKDIR /src
COPY src/TrueMarket.Authorizer/TrueMarket.Authorizer.csproj ./
RUN dotnet restore TrueMarket.Authorizer.csproj

COPY src/TrueMarket.Authorizer/ ./
RUN dotnet publish TrueMarket.Authorizer.csproj -c Release -o /app/publish

FROM public.ecr.aws/lambda/dotnet:8 AS runtime
COPY --from=build /app/publish ${LAMBDA_TASK_ROOT}
CMD ["TrueMarket.Authorizer::TrueMarket.Authorizer.Function::FunctionHandler"]
