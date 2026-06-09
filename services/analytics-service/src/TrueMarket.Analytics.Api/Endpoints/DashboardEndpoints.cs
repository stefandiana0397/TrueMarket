namespace TrueMarket.Analytics.Api.Endpoints;

public static class DashboardEndpoints
{
    public static WebApplication MapDashboardEndpoints(this WebApplication app)
    {
        var group = app.MapGroup("/api/dashboard").WithTags("Analytics").RequireAuthorization();

        group.MapGet("/seller/{sellerId:guid}", GetSellerDashboardAsync)
            .WithName("GetSellerDashboard")
            .Produces<SellerDashboardDto>(200);

        group.MapGet("/seller/{sellerId:guid}/revenue", GetRevenueAsync)
            .WithName("GetSellerRevenue")
            .Produces<RevenueDto>(200);

        group.MapGet("/seller/{sellerId:guid}/top-products", GetTopProductsAsync)
            .WithName("GetTopProducts")
            .Produces<IReadOnlyList<TopProductDto>>(200);

        return app;
    }

    private static IResult GetSellerDashboardAsync(Guid sellerId)
    {
        // In production this would query Athena or a pre-aggregated DynamoDB table
        // built by an AWS Glue ETL job over the S3 event store.
        return Results.Ok(new SellerDashboardDto(
            SellerId: sellerId,
            TotalOrders: 0,
            TotalRevenue: 0.0m,
            AverageOrderValue: 0.0m,
            TotalProductsSold: 0,
            Period: "last-30-days",
            GeneratedAt: DateTime.UtcNow,
            Note: "Live data: query Athena using events stored in S3."));
    }

    private static IResult GetRevenueAsync(
        Guid sellerId,
        string? period = "last-30-days")
    {
        return Results.Ok(new RevenueDto(
            sellerId, period ?? "last-30-days",
            new List<RevenueDataPoint>(), DateTime.UtcNow));
    }

    private static IResult GetTopProductsAsync(
        Guid sellerId,
        int limit = 10)
    {
        return Results.Ok(Array.Empty<TopProductDto>());
    }
}

public sealed record SellerDashboardDto(
    Guid SellerId,
    long TotalOrders,
    decimal TotalRevenue,
    decimal AverageOrderValue,
    long TotalProductsSold,
    string Period,
    DateTime GeneratedAt,
    string Note
);

public sealed record RevenueDto(
    Guid SellerId,
    string Period,
    IReadOnlyList<RevenueDataPoint> DataPoints,
    DateTime GeneratedAt
);

public sealed record RevenueDataPoint(string Date, decimal Amount, long OrderCount);

public sealed record TopProductDto(
    Guid ProductId,
    string ProductName,
    long UnitsSold,
    decimal Revenue
);
