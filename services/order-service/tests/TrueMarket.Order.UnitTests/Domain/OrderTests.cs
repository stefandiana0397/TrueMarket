using FluentAssertions;
using TrueMarket.Order.Domain.Aggregates;
using TrueMarket.Order.Domain.Enums;
using TrueMarket.Order.Domain.ValueObjects;
using Xunit;

namespace TrueMarket.Order.UnitTests.Domain;

public sealed class OrderTests
{
    private static readonly Guid ValidBuyerId = Guid.NewGuid();

    private static IReadOnlyList<OrderItemRequest> OneItem(decimal price = 29.99m) =>
    [
        new OrderItemRequest(Guid.NewGuid(), "Test Product", 2, price, "USD")
    ];

    private static Address ValidAddress() =>
        Address.Create("123 Main St", "Springfield", "IL", "62701", "US");

    // ── Place ─────────────────────────────────────────────────────────────────

    [Fact]
    public void Place_WithValidData_ReturnsSuccessWithOrder()
    {
        var result = Order.Place(ValidBuyerId, OneItem(), ValidAddress());

        result.IsSuccess.Should().BeTrue();
        result.Value.Should().NotBeNull();
        result.Value!.Status.Should().Be(OrderStatus.Pending);
        result.Value.BuyerId.Should().Be(ValidBuyerId);
        result.Value.Items.Should().HaveCount(1);
    }

    [Fact]
    public void Place_WithEmptyBuyerId_ReturnsFailure()
    {
        var result = Order.Place(Guid.Empty, OneItem(), ValidAddress());

        result.IsFailure.Should().BeTrue();
        result.Error.Should().Contain("BuyerId");
    }

    [Fact]
    public void Place_WithNoItems_ReturnsFailure()
    {
        var result = Order.Place(ValidBuyerId, [], ValidAddress());

        result.IsFailure.Should().BeTrue();
        result.Error.Should().Contain("item");
    }

    [Fact]
    public void Place_CalculatesTotalCorrectly()
    {
        var items = new List<OrderItemRequest>
        {
            new(Guid.NewGuid(), "Item A", 3, 10.00m, "USD"),
            new(Guid.NewGuid(), "Item B", 1, 25.50m, "USD")
        };

        var result = Order.Place(ValidBuyerId, items, ValidAddress());

        result.IsSuccess.Should().BeTrue();
        result.Value!.TotalAmount.Amount.Should().Be(55.50m); // 3*10 + 1*25.50
        result.Value.TotalAmount.Currency.Should().Be("USD");
    }

    [Fact]
    public void Place_RaisesOrderPlacedDomainEvent()
    {
        var result = Order.Place(ValidBuyerId, OneItem(), ValidAddress());

        result.Value!.DomainEvents.Should().ContainSingle()
            .Which.Should().BeOfType<OrderPlacedDomainEvent>();
    }

    // ── Confirm ───────────────────────────────────────────────────────────────

    [Fact]
    public void Confirm_WhenPending_SetsStatusConfirmed()
    {
        var order = Order.Place(ValidBuyerId, OneItem(), ValidAddress()).Value!;

        var result = order.Confirm("pi_stripe_123");

        result.IsSuccess.Should().BeTrue();
        order.Status.Should().Be(OrderStatus.Confirmed);
        order.PaymentIntentId.Should().Be("pi_stripe_123");
        order.ConfirmedAt.Should().NotBeNull();
    }

    [Fact]
    public void Confirm_WithoutPaymentIntentId_ReturnsFailure()
    {
        var order = Order.Place(ValidBuyerId, OneItem(), ValidAddress()).Value!;

        var result = order.Confirm(string.Empty);

        result.IsFailure.Should().BeTrue();
        order.Status.Should().Be(OrderStatus.Pending);
    }

    [Fact]
    public void Confirm_WhenAlreadyCancelled_ReturnsFailure()
    {
        var order = Order.Place(ValidBuyerId, OneItem(), ValidAddress()).Value!;
        order.Cancel("Changed mind");

        var result = order.Confirm("pi_stripe_123");

        result.IsFailure.Should().BeTrue();
        result.Error.Should().Contain("Cancelled");
    }

    [Fact]
    public void Confirm_RaisesOrderConfirmedDomainEvent()
    {
        var order = Order.Place(ValidBuyerId, OneItem(), ValidAddress()).Value!;
        order.ClearDomainEvents();

        order.Confirm("pi_stripe_456");

        order.DomainEvents.Should().ContainSingle()
            .Which.Should().BeOfType<OrderConfirmedDomainEvent>();
    }

    // ── Cancel ────────────────────────────────────────────────────────────────

    [Fact]
    public void Cancel_WhenPending_SetsStatusCancelled()
    {
        var order = Order.Place(ValidBuyerId, OneItem(), ValidAddress()).Value!;

        var result = order.Cancel("Customer requested");

        result.IsSuccess.Should().BeTrue();
        order.Status.Should().Be(OrderStatus.Cancelled);
        order.CancellationReason.Should().Be("Customer requested");
        order.CancelledAt.Should().NotBeNull();
    }

    [Fact]
    public void Cancel_WithEmptyReason_ReturnsFailure()
    {
        var order = Order.Place(ValidBuyerId, OneItem(), ValidAddress()).Value!;

        var result = order.Cancel(string.Empty);

        result.IsFailure.Should().BeTrue();
        order.Status.Should().Be(OrderStatus.Pending);
    }

    [Fact]
    public void Cancel_WhenShipped_ReturnsFailure()
    {
        var order = Order.Place(ValidBuyerId, OneItem(), ValidAddress()).Value!;
        order.Confirm("pi_123");
        order.MarkFulfilling();
        // Simulate shipped via reflection for test coverage
        typeof(Order.Domain.Aggregates.Order)
            .GetProperty(nameof(Order.Domain.Aggregates.Order.Status))!
            .SetValue(order, OrderStatus.Shipped);

        var result = order.Cancel("Too late");

        result.IsFailure.Should().BeTrue();
        result.Error.Should().Contain("Shipped");
    }

    [Fact]
    public void Cancel_RaisesOrderCancelledDomainEvent()
    {
        var order = Order.Place(ValidBuyerId, OneItem(), ValidAddress()).Value!;
        order.ClearDomainEvents();

        order.Cancel("No longer needed");

        order.DomainEvents.Should().ContainSingle()
            .Which.Should().BeOfType<OrderCancelledDomainEvent>();
    }

    // ── Version ───────────────────────────────────────────────────────────────

    [Fact]
    public void Place_SetsVersionTo1()
    {
        var order = Order.Place(ValidBuyerId, OneItem(), ValidAddress()).Value!;
        order.Version.Should().Be(1);
    }

    [Fact]
    public void Confirm_IncrementsVersion()
    {
        var order = Order.Place(ValidBuyerId, OneItem(), ValidAddress()).Value!;
        var versionAfterPlace = order.Version;

        order.Confirm("pi_789");

        order.Version.Should().Be(versionAfterPlace + 1);
    }
}
