namespace TrueMarket.Review.Domain.Aggregates;

public sealed class Review
{
    public Guid Id { get; private init; } = Guid.NewGuid();
    public Guid ProductId { get; private init; }
    public Guid BuyerId { get; private init; }
    public Guid OrderId { get; private init; }
    public int Rating { get; private init; }  // 1-5 stars
    public string Title { get; private init; } = string.Empty;
    public string Body { get; private init; } = string.Empty;
    public bool IsVerifiedPurchase { get; private init; }
    public int HelpfulVotes { get; private set; }
    public DateTime CreatedAt { get; private init; } = DateTime.UtcNow;
    public DateTime? UpdatedAt { get; private set; }

    private Review() { }

    public static Review Create(
        Guid productId, Guid buyerId, Guid orderId,
        int rating, string title, string body, bool isVerifiedPurchase = false)
    {
        if (productId == Guid.Empty) throw new ArgumentException("ProductId required.");
        if (buyerId == Guid.Empty) throw new ArgumentException("BuyerId required.");
        if (rating is < 1 or > 5) throw new ArgumentOutOfRangeException(nameof(rating), "Rating must be 1-5.");
        if (string.IsNullOrWhiteSpace(title)) throw new ArgumentException("Title required.");

        return new Review
        {
            ProductId = productId,
            BuyerId = buyerId,
            OrderId = orderId,
            Rating = rating,
            Title = title.Trim(),
            Body = body?.Trim() ?? string.Empty,
            IsVerifiedPurchase = isVerifiedPurchase
        };
    }

    public void MarkHelpful() => HelpfulVotes++;
}
