using FluentAssertions;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using TrueMarket.Contracts.Events;
using TrueMarket.Order.Application.Commands;
using TrueMarket.Order.Application.DTOs;
using TrueMarket.Order.Application.Interfaces;
using Xunit;

namespace TrueMarket.Order.UnitTests.Application;

public sealed class PlaceOrderCommandHandlerTests
{
    private readonly Mock<IOrderRepository> _repoMock = new();
    private readonly Mock<IEventPublisher> _publisherMock = new();
    private readonly PlaceOrderCommandHandler _handler;

    public PlaceOrderCommandHandlerTests()
    {
        _handler = new PlaceOrderCommandHandler(
            _repoMock.Object,
            _publisherMock.Object,
            NullLogger<PlaceOrderCommandHandler>.Instance);
    }

    private static PlaceOrderCommand ValidCommand() => new(
        BuyerId: Guid.NewGuid(),
        Items:
        [
            new PlaceOrderItemRequest(Guid.NewGuid(), "Widget Pro", 2, 49.99m, "USD")
        ],
        ShippingAddress: new AddressDto("10 Downing St", "London", "ENG", "SW1A 2AA", "GB")
    );

    [Fact]
    public async Task Handle_WithValidCommand_ReturnsSuccess()
    {
        _repoMock.Setup(r => r.AddAsync(It.IsAny<Domain.Aggregates.Order>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);
        _repoMock.Setup(r => r.SaveChangesAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(1);
        _publisherMock.Setup(p => p.PublishAsync(It.IsAny<OrderPlacedEvent>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        var result = await _handler.Handle(ValidCommand(), CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        result.OrderId.Should().NotBeNull().And.NotBe(Guid.Empty);
        result.Error.Should().BeNull();
    }

    [Fact]
    public async Task Handle_WithValidCommand_SavesOrderToRepository()
    {
        Domain.Aggregates.Order? savedOrder = null;
        _repoMock.Setup(r => r.AddAsync(It.IsAny<Domain.Aggregates.Order>(), It.IsAny<CancellationToken>()))
            .Callback<Domain.Aggregates.Order, CancellationToken>((o, _) => savedOrder = o)
            .Returns(Task.CompletedTask);
        _repoMock.Setup(r => r.SaveChangesAsync(It.IsAny<CancellationToken>())).ReturnsAsync(1);
        _publisherMock.Setup(p => p.PublishAsync(It.IsAny<OrderPlacedEvent>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        var command = ValidCommand();
        await _handler.Handle(command, CancellationToken.None);

        savedOrder.Should().NotBeNull();
        savedOrder!.BuyerId.Should().Be(command.BuyerId);
        savedOrder.Items.Should().HaveCount(1);
    }

    [Fact]
    public async Task Handle_WithValidCommand_PublishesOrderPlacedEvent()
    {
        _repoMock.Setup(r => r.AddAsync(It.IsAny<Domain.Aggregates.Order>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);
        _repoMock.Setup(r => r.SaveChangesAsync(It.IsAny<CancellationToken>())).ReturnsAsync(1);

        OrderPlacedEvent? capturedEvent = null;
        _publisherMock.Setup(p => p.PublishAsync(It.IsAny<OrderPlacedEvent>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .Callback<OrderPlacedEvent, string, CancellationToken>((e, _, _) => capturedEvent = e)
            .Returns(Task.CompletedTask);

        var command = ValidCommand();
        await _handler.Handle(command, CancellationToken.None);

        capturedEvent.Should().NotBeNull();
        capturedEvent!.BuyerId.Should().Be(command.BuyerId);
        capturedEvent.Items.Should().HaveCount(1);
    }

    [Fact]
    public async Task Handle_WithEmptyBuyerId_ReturnsFailure()
    {
        var command = new PlaceOrderCommand(
            Guid.Empty,
            [new PlaceOrderItemRequest(Guid.NewGuid(), "Item", 1, 10m, "USD")],
            new AddressDto("St", "City", "State", "00000", "US"));

        var result = await _handler.Handle(command, CancellationToken.None);

        result.IsSuccess.Should().BeFalse();
        result.Error.Should().NotBeNullOrEmpty();
        _repoMock.Verify(r => r.AddAsync(It.IsAny<Domain.Aggregates.Order>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Handle_WithNoItems_ReturnsFailure()
    {
        var command = new PlaceOrderCommand(
            Guid.NewGuid(),
            [],
            new AddressDto("St", "City", "State", "00000", "US"));

        var result = await _handler.Handle(command, CancellationToken.None);

        result.IsSuccess.Should().BeFalse();
        _publisherMock.Verify(
            p => p.PublishAsync(It.IsAny<OrderPlacedEvent>(), It.IsAny<string>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }
}
