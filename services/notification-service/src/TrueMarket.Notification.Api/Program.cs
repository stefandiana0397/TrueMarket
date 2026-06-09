using MassTransit;
using Serilog;
using TrueMarket.Contracts.Events;
using TrueMarket.Notification.Application.Commands;
using TrueMarket.Notification.Application.Email;
using TrueMarket.Notification.Infrastructure.Email;
using TrueMarket.Notification.Infrastructure.Messaging.Consumers;

var builder = WebApplication.CreateBuilder(args);

builder.Host.UseSerilog((ctx, cfg) => cfg.ReadFrom.Configuration(ctx.Configuration).WriteTo.Console());

var kafkaBootstrapServers = builder.Configuration["Kafka:BootstrapServers"] ?? "localhost:9092";

builder.Services.AddSingleton<IEmailSender, SesEmailSender>();
builder.Services.AddMediatR(cfg =>
    cfg.RegisterServicesFromAssembly(typeof(SendEmailCommand).Assembly));

builder.Services.AddMassTransit(x =>
{
    x.AddConsumer<OrderConfirmedConsumer>();
    x.AddConsumer<PaymentFailedConsumer>();
    x.UsingInMemory();

    x.AddRider(rider =>
    {
        rider.AddConsumer<OrderConfirmedConsumer>();
        rider.AddConsumer<PaymentFailedConsumer>();

        rider.UsingKafka((ctx, k) =>
        {
            k.Host(kafkaBootstrapServers);
            k.TopicEndpoint<OrderConfirmedEvent>("order.confirmed", "notification-service", e =>
            {
                e.ConfigureConsumer<OrderConfirmedConsumer>(ctx);
                e.UseMessageRetry(r => r.Interval(3, TimeSpan.FromSeconds(5)));
            });
            k.TopicEndpoint<PaymentFailedEvent>("payment.failed", "notification-service", e =>
            {
                e.ConfigureConsumer<PaymentFailedConsumer>(ctx);
                e.UseMessageRetry(r => r.Interval(3, TimeSpan.FromSeconds(5)));
            });
        });
    });
});

builder.Services.AddHealthChecks();
builder.Services.AddEndpointsApiExplorer();

var app = builder.Build();
app.MapHealthChecks("/health/live");
app.MapHealthChecks("/health/ready");
app.MapGet("/", () => "Notification Service is running.");
await app.RunAsync();
