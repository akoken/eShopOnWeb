using System.Security.Claims;
using Mediator;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.eShopWeb.Web.Controllers;
using Microsoft.eShopWeb.Web.Features.OrderDetails;
using Microsoft.eShopWeb.Web.ViewModels;
using NSubstitute;
using Xunit;

namespace Microsoft.eShopWeb.UnitTests.Web.Controllers;

// Brief 000-order-detail-ownership: OrderController.Detail maps the handler's
// outcome to a view, 404 or Forbid, and identifies the buyer only from the
// signed-in user.
public class OrderControllerDetail
{
    private const string SignedInBuyerName = "signed.in.buyer@example.com";
    private const string OrderOwnerName = "order.owner@example.com";
    private const int RequestedOrderId = 7;
    private const string TestAuthenticationType = "TestAuthentication";

    private readonly IMediator _mediator = Substitute.For<IMediator>();
    private readonly DefaultHttpContext _httpContext = new()
    {
        User = new ClaimsPrincipal(new ClaimsIdentity(
            new[] { new Claim(ClaimTypes.Name, SignedInBuyerName) }, TestAuthenticationType))
    };
    private readonly OrderController _controller;

    public OrderControllerDetail()
    {
        _controller = new OrderController(_mediator)
        {
            ControllerContext = new ControllerContext { HttpContext = _httpContext }
        };
    }

    // AC-001
    [Fact]
    public async Task Detail_HandlerFindsOwnOrder_ReturnsViewWithOrderDetail()
    {
        var ownOrderDetail = new OrderDetailViewModel { OrderNumber = RequestedOrderId };
        GivenHandlerReturns(GetOrderDetailsResult.Found(ownOrderDetail));

        var actionResult = await _controller.Detail(RequestedOrderId);

        var view = Assert.IsType<ViewResult>(actionResult);
        Assert.Same(ownOrderDetail, view.Model);
    }

    // AC-002
    [Fact]
    public async Task Detail_HandlerReportsAnotherBuyersOrder_ReturnsForbid()
    {
        GivenHandlerReturns(GetOrderDetailsResult.Forbidden());

        var actionResult = await _controller.Detail(RequestedOrderId);

        Assert.IsType<ForbidResult>(actionResult);
    }

    // AC-003: a missing order answers 404, no longer 400.
    [Fact]
    public async Task Detail_HandlerReportsMissingOrder_ReturnsNotFoundNotBadRequest()
    {
        GivenHandlerReturns(GetOrderDetailsResult.NotFound());

        var actionResult = await _controller.Detail(RequestedOrderId);

        Assert.IsType<NotFoundResult>(actionResult);
    }

    // AC-004: a buyer identity in the query string never reaches the handler.
    [Fact]
    public async Task Detail_QueryStringNamesOrderOwner_SendsSignedInBuyerName()
    {
        _httpContext.Request.QueryString = QueryString.Create("buyerId", OrderOwnerName);
        GivenHandlerReturns(GetOrderDetailsResult.Forbidden());

        await _controller.Detail(RequestedOrderId);

        await _mediator.Received(1).Send(
            Arg.Is<GetOrderDetails>(request => request.UserName == SignedInBuyerName && request.OrderId == RequestedOrderId),
            Arg.Any<CancellationToken>());
    }

    private void GivenHandlerReturns(GetOrderDetailsResult result)
    {
        _mediator.Send(Arg.Any<GetOrderDetails>(), Arg.Any<CancellationToken>())
            .Returns(new ValueTask<GetOrderDetailsResult>(result));
    }
}
