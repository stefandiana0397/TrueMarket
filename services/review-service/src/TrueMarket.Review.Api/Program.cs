using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Storage;
using Serilog;
using TrueMarket.Review.Api.Endpoints;
using TrueMarket.Review.Infrastructure.Persistence;

var builder = WebApplication.CreateBuilder(args);

builder.Host.UseSerilog((ctx, cfg) => cfg.ReadFrom.Configuration(ctx.Configuration).WriteTo.Console());

var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")!;

builder.Services.AddDbContext<ReviewDbContext>(opt =>
    opt.UseNpgsql(connectionString, npg => npg.EnableRetryOnFailure(3)));

builder.Services.AddAuthentication().AddJwtBearer(opt =>
    opt.Authority = builder.Configuration["Jwt:Authority"]);
builder.Services.AddAuthorization();
builder.Services.AddHealthChecks();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

var app = builder.Build();
if (app.Environment.IsDevelopment()) { app.UseSwagger(); app.UseSwaggerUI(); }
app.UseAuthentication();
app.UseAuthorization();
app.MapReviewEndpoints();
app.MapHealthChecks("/health/live");

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<ReviewDbContext>();
    var conn = db.Database.GetDbConnection();
    await conn.OpenAsync();
    using (var cmd = conn.CreateCommand())
    {
        cmd.CommandText = "CREATE SCHEMA IF NOT EXISTS reviews";
        await cmd.ExecuteNonQueryAsync();
    }
    var creator = db.GetService<Microsoft.EntityFrameworkCore.Storage.IRelationalDatabaseCreator>();
    using (var cmd = conn.CreateCommand())
    {
        cmd.CommandText = "SELECT EXISTS(SELECT 1 FROM information_schema.tables WHERE table_schema='reviews' AND table_name='reviews')";
        var exists = (bool)(await cmd.ExecuteScalarAsync())!;
        if (!exists) await creator.CreateTablesAsync();
    }
    await conn.CloseAsync();
}

await app.RunAsync();
