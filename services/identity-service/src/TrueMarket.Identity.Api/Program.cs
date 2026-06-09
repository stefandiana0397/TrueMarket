using MediatR;
using Serilog;
using TrueMarket.Identity.Api.Endpoints;
using TrueMarket.Identity.Application.Commands;
using TrueMarket.Identity.Infrastructure.Cognito;

var builder = WebApplication.CreateBuilder(args);

builder.Host.UseSerilog((ctx, cfg) => cfg.ReadFrom.Configuration(ctx.Configuration).WriteTo.Console());

builder.Services.AddSingleton<ICognitoIdentityProvider, CognitoIdentityProvider>();
builder.Services.AddMediatR(cfg =>
    cfg.RegisterServicesFromAssembly(typeof(RegisterUserCommand).Assembly));

builder.Services.AddHealthChecks();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

var app = builder.Build();
if (app.Environment.IsDevelopment()) { app.UseSwagger(); app.UseSwaggerUI(); }
app.MapAuthEndpoints();
app.MapHealthChecks("/health/live");
await app.RunAsync();
