using FluentValidation;
using TrueMarket.Order.Application.Commands;

namespace TrueMarket.Order.Application.Validators;

public sealed class PlaceOrderValidator : AbstractValidator<PlaceOrderCommand>
{
    private static readonly HashSet<string> SupportedCurrencies = ["USD", "EUR", "GBP", "CAD", "AUD"];

    public PlaceOrderValidator()
    {
        RuleFor(x => x.BuyerId)
            .NotEmpty().WithMessage("Buyer ID is required.");

        RuleFor(x => x.Items)
            .NotEmpty().WithMessage("Order must contain at least one item.")
            .Must(items => items.Count <= 50).WithMessage("Order cannot contain more than 50 items.");

        RuleForEach(x => x.Items).ChildRules(item =>
        {
            item.RuleFor(i => i.ProductId)
                .NotEmpty().WithMessage("Product ID is required.");

            item.RuleFor(i => i.ProductName)
                .NotEmpty().WithMessage("Product name is required.")
                .MaximumLength(200).WithMessage("Product name cannot exceed 200 characters.");

            item.RuleFor(i => i.Quantity)
                .GreaterThan(0).WithMessage("Quantity must be at least 1.")
                .LessThanOrEqualTo(999).WithMessage("Quantity cannot exceed 999.");

            item.RuleFor(i => i.UnitPrice)
                .GreaterThan(0).WithMessage("Unit price must be positive.");

            item.RuleFor(i => i.Currency)
                .NotEmpty().WithMessage("Currency is required.")
                .Must(c => SupportedCurrencies.Contains(c.ToUpperInvariant()))
                .WithMessage($"Currency must be one of: {string.Join(", ", SupportedCurrencies)}.");
        });

        RuleFor(x => x.ShippingAddress).NotNull().WithMessage("Shipping address is required.");

        When(x => x.ShippingAddress is not null, () =>
        {
            RuleFor(x => x.ShippingAddress.Street)
                .NotEmpty().WithMessage("Street is required.")
                .MaximumLength(200);

            RuleFor(x => x.ShippingAddress.City)
                .NotEmpty().WithMessage("City is required.")
                .MaximumLength(100);

            RuleFor(x => x.ShippingAddress.PostalCode)
                .NotEmpty().WithMessage("Postal code is required.")
                .MaximumLength(20);

            RuleFor(x => x.ShippingAddress.Country)
                .NotEmpty().WithMessage("Country is required.")
                .Length(2).WithMessage("Country must be a 2-letter ISO code.");
        });
    }
}
