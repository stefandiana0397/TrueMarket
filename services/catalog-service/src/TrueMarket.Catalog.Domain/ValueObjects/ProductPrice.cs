namespace TrueMarket.Catalog.Domain.ValueObjects;

public sealed record ProductPrice(decimal Amount, string Currency)
{
    public static ProductPrice Of(decimal amount, string currency = "USD")
    {
        if (amount < 0) throw new ArgumentException("Price cannot be negative.", nameof(amount));
        if (string.IsNullOrWhiteSpace(currency)) throw new ArgumentException("Currency required.", nameof(currency));
        return new ProductPrice(amount, currency.ToUpperInvariant());
    }

    public override string ToString() => $"{Amount:F2} {Currency}";
}
