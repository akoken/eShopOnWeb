using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using Microsoft.eShopWeb.Acceptance.Drivers;

namespace Microsoft.eShopWeb.Acceptance.Dsl;

// Layer 2 - internal DSL. Domain vocabulary only; never imports a transport.
public sealed class AcceptanceDsl
{
    private const string HomePath = "/";
    private const string AddToBasketPath = "/basket/index";
    private const string CheckoutPath = "/basket/checkout";
    private const string MyOrdersPath = "/order/my-orders";
    private const string OrderDetailPathPrefix = "/order/detail/";
    private const string AccessDeniedPath = "/Identity/Account/AccessDenied";
    private const string AccessDeniedText = "Access denied";
    private const string ShippingAddressHeading = "Shipping Address";
    private const string OrderItemsHeading = "ORDER DETAILS";
    private const string CatalogItemIdField = "id";
    private const int StatusOk = 200;
    private const int StatusNotFound = 404;

    // A catalog item the startup seed always creates (src/Infrastructure/Data/CatalogContextSeed.cs).
    private const string OrderableCatalogItemId = "2";

    private static readonly Regex OrderDetailLink =
        new Regex("/order/detail/(\\d+)", RegexOptions.IgnoreCase | RegexOptions.Compiled);

    private readonly IAcceptanceDriver _driver;
    private readonly HashSet<string> _signedIn = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

    public AcceptanceDsl(IAcceptanceDriver driver) => _driver = driver;

    // The three verbs below are the per-shape bootstrap-smoke seeds - the
    // hello-world test exercises exactly the one matching the SUT shape.
    // Future briefs add real AC-XXX verbs via the plan/execute workflow.

    // AC-000: bootstrap smoke (web-fullstack / api-only); the default "" fetches
    // the readiness URL exactly as the playbook records it.
    public bool LandingPageLoads(string path = "") => _driver.Fetch(path).Ok;

    // AC-000: bootstrap smoke (cli)
    public bool CliRespondsToHelp() => _driver.Fetch("--help").Ok;

    // AC-000: bootstrap smoke (library)
    public bool ExposesPublicApi(string typeName) => _driver.Fetch(typeName).Ok;

    // The buyer signs in, puts a catalog item in the basket and pays;
    // returns the order number the checkout created.
    // AC-001, AC-002, AC-004
    public int PlaceOrderAs(Buyer buyer)
    {
        EnsureSignedIn(buyer);
        var ordersBefore = OrderNumbersOf(buyer);

        Require(_driver.Exec(HttpDriver.SubmitFormAction, new Dictionary<string, object>
        {
            [HttpDriver.SessionParameter] = buyer.Email,
            [HttpDriver.PathParameter] = HomePath,
            [HttpDriver.TargetParameter] = AddToBasketPath,
            [HttpDriver.FieldsParameter] = new Dictionary<string, string> { [CatalogItemIdField] = OrderableCatalogItemId },
        }), "add a catalog item to the basket of " + buyer);

        Require(_driver.Exec(HttpDriver.SubmitFormAction, new Dictionary<string, object>
        {
            [HttpDriver.SessionParameter] = buyer.Email,
            [HttpDriver.PathParameter] = CheckoutPath,
            [HttpDriver.CarryHiddenInputsParameter] = true,
        }), "check out the basket of " + buyer);

        var newOrders = OrderNumbersOf(buyer).Except(ordersBefore).ToList();
        if (newOrders.Count != 1)
        {
            throw new InvalidOperationException(
                "Expected checkout to create exactly one order for " + buyer + ", found " + newOrders.Count + ".");
        }
        return newOrders[0];
    }

    // The buyer opens /order/detail/{orderNumber}, optionally with a query
    // string, following redirects.
    // AC-001, AC-002, AC-003, AC-004
    public OrderDetailOutcome OpenOrderDetailAs(Buyer buyer, int orderNumber, string query = null)
    {
        EnsureSignedIn(buyer);
        var path = OrderDetailPathPrefix + orderNumber + (string.IsNullOrEmpty(query) ? "" : "?" + query.TrimStart('?'));
        var result = _driver.Exec(HttpDriver.GetAction, new Dictionary<string, object>
        {
            [HttpDriver.SessionParameter] = buyer.Email,
            [HttpDriver.PathParameter] = path,
        });
        return new OrderDetailOutcome(
            (int)result.Observation[HttpDriver.StatusKey],
            (string)result.Observation[HttpDriver.PathKey],
            (string)result.Observation[HttpDriver.BodyKey]);
    }

    // The detail page of that order is shown (number, shipping address,
    // items, total).
    // AC-001
    public bool OrderDetailIsShown(OrderDetailOutcome outcome, int orderNumber)
    {
        return outcome.Status == StatusOk
            && string.Equals(outcome.FinalPath, OrderDetailPathPrefix + orderNumber, StringComparison.OrdinalIgnoreCase)
            && ShowsOrderNumber(outcome, orderNumber)
            && outcome.Body.Contains(ShippingAddressHeading)
            && outcome.Body.Contains(OrderItemsHeading);
    }

    // The buyer was taken to the Access denied page and sees none of the
    // order's detail.
    // AC-002, AC-004
    public bool OrderDetailIsAccessDenied(OrderDetailOutcome outcome, int orderNumber)
    {
        return IsAccessDeniedPage(outcome) && !ShowsAnyOrderDetail(outcome, orderNumber);
    }

    // Not found (404), not bad request, and not the Access denied page.
    // AC-003
    public bool OrderDetailIsNotFound(OrderDetailOutcome outcome)
    {
        return outcome.Status == StatusNotFound && !IsAccessDeniedPage(outcome);
    }

    private static bool IsAccessDeniedPage(OrderDetailOutcome outcome)
    {
        return string.Equals(outcome.FinalPath, AccessDeniedPath, StringComparison.OrdinalIgnoreCase)
            && outcome.Body.Contains(AccessDeniedText);
    }

    private static bool ShowsAnyOrderDetail(OrderDetailOutcome outcome, int orderNumber)
    {
        return ShowsOrderNumber(outcome, orderNumber)
            || outcome.Body.Contains(ShippingAddressHeading)
            || outcome.Body.Contains(OrderItemsHeading);
    }

    // The detail view renders the number as its own cell: <section ...>{n}</section>.
    private static bool ShowsOrderNumber(OrderDetailOutcome outcome, int orderNumber)
    {
        return Regex.IsMatch(outcome.Body, "esh-orders-detail-item[^\"]*\">\\s*" + orderNumber + "\\s*</section>");
    }

    private List<int> OrderNumbersOf(Buyer buyer)
    {
        var result = _driver.Exec(HttpDriver.GetAction, new Dictionary<string, object>
        {
            [HttpDriver.SessionParameter] = buyer.Email,
            [HttpDriver.PathParameter] = MyOrdersPath,
        });
        Require(result, "list the orders of " + buyer);
        return OrderDetailLink.Matches((string)result.Observation[HttpDriver.BodyKey])
            .Select(match => int.Parse(match.Groups[1].Value))
            .Distinct()
            .ToList();
    }

    private void EnsureSignedIn(Buyer buyer)
    {
        if (_signedIn.Contains(buyer.Email))
        {
            return;
        }
        Require(_driver.Exec(HttpDriver.SignInAction, new Dictionary<string, object>
        {
            [HttpDriver.SessionParameter] = buyer.Email,
            [HttpDriver.EmailParameter] = buyer.Email,
            [HttpDriver.PasswordParameter] = buyer.Password,
        }), "sign in as " + buyer);
        _signedIn.Add(buyer.Email);
    }

    // A failed setup step is a harness error, never a product verdict.
    private static void Require(Result result, string step)
    {
        if (!result.Ok)
        {
            throw new InvalidOperationException(
                "Could not " + step + ": status " + result.Observation[HttpDriver.StatusKey]
                + " at " + result.Observation[HttpDriver.PathKey] + ".");
        }
    }
}
