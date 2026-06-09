using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using ReviewEntity = TrueMarket.Review.Domain.Aggregates.Review;
using TrueMarket.Review.Infrastructure.Persistence;

namespace TrueMarket.Review.Api.Endpoints;

public static class ReviewEndpoints
{
    public static WebApplication MapReviewEndpoints(this WebApplication app)
    {
        var group = app.MapGroup("/api").WithTags("Reviews");

        group.MapPost("/reviews", CreateReviewAsync)
            .RequireAuthorization()
            .WithName("CreateReview")
            .Produces<ReviewDto>(201)
            .Produces<ValidationProblemDetails>(422);

        group.MapGet("/products/{productId:guid}/reviews", GetProductReviewsAsync)
            .WithName("GetProductReviews")
            .Produces<IReadOnlyList<ReviewDto>>(200);

        group.MapPost("/reviews/{id:guid}/helpful", MarkHelpfulAsync)
            .RequireAuthorization()
            .WithName("MarkReviewHelpful")
            .Produces(204);

        return app;
    }

    private static async Task<IResult> CreateReviewAsync(
        [FromBody] CreateReviewRequest request,
        ReviewDbContext db,
        ClaimsPrincipal user,
        CancellationToken ct)
    {
        var buyerId = Guid.TryParse(user.FindFirstValue("sub"), out var id) ? id : Guid.Empty;
        if (buyerId == Guid.Empty) return Results.Problem("Identity required.", statusCode: 401);

        // Check not already reviewed
        var existing = await db.Reviews
            .FirstOrDefaultAsync(r => r.ProductId == request.ProductId && r.BuyerId == buyerId, ct);
        if (existing is not null)
            return Results.Problem("You have already reviewed this product.", statusCode: 409);

        var review = ReviewEntity.Create(
            request.ProductId, buyerId, request.OrderId,
            request.Rating, request.Title, request.Body, isVerifiedPurchase: request.OrderId != Guid.Empty);

        db.Reviews.Add(review);
        await db.SaveChangesAsync(ct);

        return Results.Created($"/api/reviews/{review.Id}", MapToDto(review));
    }

    private static async Task<IResult> GetProductReviewsAsync(
        Guid productId,
        ReviewDbContext db,
        CancellationToken ct,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20)
    {
        var reviews = await db.Reviews
            .Where(r => r.ProductId == productId)
            .OrderByDescending(r => r.HelpfulVotes)
            .ThenByDescending(r => r.CreatedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(ct);

        var avg = reviews.Count > 0 ? reviews.Average(r => r.Rating) : 0.0;

        return Results.Ok(new ProductReviewsResponse(
            productId, reviews.Count, avg,
            reviews.Select(MapToDto).ToList()));
    }

    private static async Task<IResult> MarkHelpfulAsync(
        Guid id,
        ReviewDbContext db,
        CancellationToken ct)
    {
        var review = await db.Reviews.FindAsync([id], ct);
        if (review is null) return Results.NotFound();

        review.MarkHelpful();
        await db.SaveChangesAsync(ct);
        return Results.NoContent();
    }

    private static ReviewDto MapToDto(ReviewEntity r) =>
        new(r.Id, r.ProductId, r.BuyerId, r.Rating, r.Title, r.Body,
            r.IsVerifiedPurchase, r.HelpfulVotes, r.CreatedAt);
}

public sealed record CreateReviewRequest(
    Guid ProductId,
    Guid OrderId,
    int Rating,
    string Title,
    string Body
);

public sealed record ReviewDto(
    Guid Id,
    Guid ProductId,
    Guid BuyerId,
    int Rating,
    string Title,
    string Body,
    bool IsVerifiedPurchase,
    int HelpfulVotes,
    DateTime CreatedAt
);

public sealed record ProductReviewsResponse(
    Guid ProductId,
    int TotalCount,
    double AverageRating,
    IReadOnlyList<ReviewDto> Reviews
);
