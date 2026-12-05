using Microsoft.eShopWeb.ApplicationCore.Entities.OrderAggregate;
using Microsoft.eShopWeb.ApplicationCore.Interfaces;
using Microsoft.eShopWeb.ApplicationCore.Specifications;
using Microsoft.eShopWeb.UnitTests.Builders;
using Microsoft.eShopWeb.Web.Features.OrderDetails;
using NSubstitute;
using Xunit;

namespace Microsoft.eShopWeb.UnitTests.MediatorHandlers.OrdersTests;

// Brief 000-order-detail-ownership: the handler decides ownership from the
// signed-in buyer's name it is given, never from anything else.
public class GetOrderDetailsOwnership
{
    private const int RequestedOrderId = 42;
    private const string AnotherBuyerName = "another.buyer@example.com";
    private const string MixedCaseOwnerName = "Owner.Buyer@example.com";

    private readonly IReadRepository<Order> _orderRepository = Substitute.For<IReadRepository<Order>>();
    private readonly OrderBuilder _orderBuilder = new();

    // AC-003
    [Fact]
    public async Task Handle_OrderDoesNotExist_ReturnsNotFound()
    {
        GivenStoredOrder(null);

        var result = await HandleAs(_orderBuilder.TestBuyerId);

        Assert.Equal(GetOrderDetailsStatus.NotFound, result.Status);
        Assert.Null(result.OrderDetail);
    }

    // AC-001
    [Fact]
    public async Task Handle_OwnerRequestsOwnOrder_ReturnsFoundWithOrderDetail()
    {
        var ownersOrder = _orderBuilder.WithDefaultValues();
        GivenStoredOrder(ownersOrder);

        var result = await HandleAs(_orderBuilder.TestBuyerId);

        Assert.Equal(GetOrderDetailsStatus.Found, result.Status);
        Assert.NotNull(result.OrderDetail);
        Assert.Equal(ownersOrder.Id, result.OrderDetail.OrderNumber);
        Assert.Equal(ownersOrder.Total(), result.OrderDetail.Total);
        var orderedItem = Assert.Single(result.OrderDetail.OrderItems);
        Assert.Equal(_orderBuilder.TestProductName, orderedItem.ProductName);
    }

    // AC-002: regression test for the reported defect - another buyer's
    // order detail was returned to whoever asked for it.
    [Fact]
    public async Task Handle_AnotherBuyersOrder_ReturnsForbiddenWithoutOrderDetail()
    {
        GivenStoredOrder(_orderBuilder.WithDefaultValues());

        var result = await HandleAs(AnotherBuyerName);

        Assert.Equal(GetOrderDetailsStatus.Forbidden, result.Status);
        Assert.Null(result.OrderDetail);
    }

    // AC-002, AC-004: deny by default - buyer names are compared ordinally,
    // so a name that differs only by case is another buyer.
    [Fact]
    public async Task Handle_BuyerNameDiffersOnlyByCase_ReturnsForbidden()
    {
        var mixedCaseOwnersOrder = new Order(MixedCaseOwnerName, new AddressBuilder().WithDefaultValues(),
            new List<OrderItem> { new(_orderBuilder.TestCatalogItemOrdered, _orderBuilder.TestUnitPrice, _orderBuilder.TestUnits) });
        GivenStoredOrder(mixedCaseOwnersOrder);

        var result = await HandleAs(MixedCaseOwnerName.ToLowerInvariant());

        Assert.Equal(GetOrderDetailsStatus.Forbidden, result.Status);
        Assert.Null(result.OrderDetail);
    }

    private void GivenStoredOrder(Order? order)
    {
        _orderRepository.FirstOrDefaultAsync(Arg.Any<OrderWithItemsByIdSpec>(), Arg.Any<CancellationToken>())
            .Returns(order);
    }

    private async Task<GetOrderDetailsResult> HandleAs(string signedInBuyerName)
    {
        var handler = new GetOrderDetailsHandler(_orderRepository);
        var request = new eShopWeb.Web.Features.OrderDetails.GetOrderDetails(signedInBuyerName, RequestedOrderId);
        return await handler.Handle(request, TestContext.Current.CancellationToken);
    }
}
