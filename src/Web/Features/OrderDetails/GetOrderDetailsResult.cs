using Microsoft.eShopWeb.Web.ViewModels;

namespace Microsoft.eShopWeb.Web.Features.OrderDetails;

/// <summary>
/// How a request for an order's detail ended for the requesting buyer.
/// </summary>
public enum GetOrderDetailsStatus
{
    /// <summary>The order exists and belongs to the requesting buyer.</summary>
    Found,

    /// <summary>No order has the requested number.</summary>
    NotFound,

    /// <summary>The order exists but belongs to another buyer.</summary>
    Forbidden
}

/// <summary>
/// Outcome of <see cref="GetOrderDetails"/>. <see cref="OrderDetail"/> is non-null only when
/// <see cref="Status"/> is <see cref="GetOrderDetailsStatus.Found"/>, so another buyer's order
/// never leaves the handler.
/// </summary>
/// <param name="Status">How the request ended.</param>
/// <param name="OrderDetail">The order's detail when found; otherwise null.</param>
public sealed record GetOrderDetailsResult(GetOrderDetailsStatus Status, OrderDetailViewModel? OrderDetail)
{
    /// <summary>The requesting buyer's own order.</summary>
    /// <param name="orderDetail">The order's detail view model.</param>
    public static GetOrderDetailsResult Found(OrderDetailViewModel orderDetail) =>
        new(GetOrderDetailsStatus.Found, orderDetail);

    /// <summary>No order has the requested number.</summary>
    public static GetOrderDetailsResult NotFound() => new(GetOrderDetailsStatus.NotFound, null);

    /// <summary>The order belongs to another buyer; carries no detail.</summary>
    public static GetOrderDetailsResult Forbidden() => new(GetOrderDetailsStatus.Forbidden, null);
}
