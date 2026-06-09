using TrueMarket.Catalog.Domain.ValueObjects;

namespace TrueMarket.Catalog.Domain.Aggregates;

public sealed class Product
{
    public Guid Id { get; private init; } = Guid.NewGuid();
    public Guid SellerId { get; private init; }
    public string Name { get; private set; } = string.Empty;
    public string Description { get; private set; } = string.Empty;
    public ProductPrice Price { get; private set; } = ProductPrice.Of(0);
    public string Category { get; private set; } = string.Empty;
    public IReadOnlyList<string> Tags => _tags.AsReadOnly();
    private readonly List<string> _tags = [];
    public string? ImageUrl { get; private set; }
    public bool IsActive { get; private set; }
    public DateTime CreatedAt { get; private init; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; private set; } = DateTime.UtcNow;

    private Product() { }

    public static Product Create(
        Guid sellerId,
        string name,
        string description,
        ProductPrice price,
        string category,
        IEnumerable<string>? tags = null,
        string? imageUrl = null)
    {
        if (sellerId == Guid.Empty) throw new ArgumentException("SellerId is required.");
        if (string.IsNullOrWhiteSpace(name)) throw new ArgumentException("Name is required.");
        if (string.IsNullOrWhiteSpace(category)) throw new ArgumentException("Category is required.");

        var product = new Product
        {
            SellerId = sellerId,
            Name = name.Trim(),
            Description = description?.Trim() ?? string.Empty,
            Price = price,
            Category = category.Trim(),
            ImageUrl = imageUrl,
            IsActive = true
        };

        if (tags is not null)
            product._tags.AddRange(tags.Where(t => !string.IsNullOrWhiteSpace(t)).Select(t => t.ToLowerInvariant()));

        return product;
    }

    public void UpdateDetails(string name, string description, ProductPrice price, string category)
    {
        Name = name.Trim();
        Description = description.Trim();
        Price = price;
        Category = category.Trim();
        UpdatedAt = DateTime.UtcNow;
    }

    public void Deactivate()
    {
        IsActive = false;
        UpdatedAt = DateTime.UtcNow;
    }

    public void Activate()
    {
        IsActive = true;
        UpdatedAt = DateTime.UtcNow;
    }
}
