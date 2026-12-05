using Microsoft.eShopWeb.Acceptance.Drivers;
using Microsoft.eShopWeb.Acceptance.Dsl;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Microsoft.eShopWeb.Acceptance.Features;

// Brief 000-order-detail-ownership: an order detail page is shown only to the
// buyer who owns the order. Channel-pinned to HTTP (the assertions read the
// rendered page), so the concrete HttpDriver is used, not the factory.
[TestClass]
public class OrderDetailOwnershipTests
{
    // A number the in-memory store never reaches.
    private const int NonexistentOrderNumber = int.MaxValue;

    private HttpDriver _driver;
    private AcceptanceDsl _dsl;

    [TestInitialize]
    public void StartSessions()
    {
        _driver = HttpDriver.FromEnvironment();
        _dsl = new AcceptanceDsl(_driver);
    }

    [TestCleanup]
    public void EndSessions()
    {
        _driver.Dispose();
    }

    // AC-001
    // aura-scenario: Scenario: The owner sees their own order detail
    [TestMethod]
    public void OwnerOpensOwnOrder_ShowsOrderDetail()
    {
        var owner = Buyers.DemoUser;
        var orderNumber = _dsl.PlaceOrderAs(owner);

        var outcome = _dsl.OpenOrderDetailAs(owner, orderNumber);

        Assert.IsTrue(_dsl.OrderDetailIsShown(outcome, orderNumber), "Expected order " + orderNumber + "'s detail, got " + outcome);
    }

    // AC-002
    // aura-scenario: Scenario: Another buyer's order is refused with Access denied
    [TestMethod]
    public void OtherBuyerOpensOrder_IsRefusedWithAccessDenied()
    {
        var owner = Buyers.DemoUser;
        var otherBuyer = Buyers.Admin;
        var orderNumber = _dsl.PlaceOrderAs(owner);

        var outcome = _dsl.OpenOrderDetailAs(otherBuyer, orderNumber);

        Assert.IsTrue(_dsl.OrderDetailIsAccessDenied(outcome, orderNumber), "Expected Access denied without detail, got " + outcome);
    }

    // AC-003
    // aura-scenario: Scenario: A missing order answers not found
    [TestMethod]
    public void BuyerOpensMissingOrder_AnswersNotFound()
    {
        var outcome = _dsl.OpenOrderDetailAs(Buyers.DemoUser, NonexistentOrderNumber);

        Assert.IsTrue(_dsl.OrderDetailIsNotFound(outcome), "Expected 404 not found, got " + outcome);
    }

    // AC-004
    // aura-scenario: Scenario: A buyer identity in the query string cannot unlock another buyer's order
    [TestMethod]
    public void OtherBuyerSuppliesOwnerIdentityInQuery_IsStillRefused()
    {
        var owner = Buyers.DemoUser;
        var otherBuyer = Buyers.Admin;
        var orderNumber = _dsl.PlaceOrderAs(owner);
        var ownerIdentityQuery = "buyerId=" + owner.Email + "&userName=" + owner.Email + "&buyerName=" + owner.Email;

        var outcome = _dsl.OpenOrderDetailAs(otherBuyer, orderNumber, ownerIdentityQuery);

        Assert.IsTrue(_dsl.OrderDetailIsAccessDenied(outcome, orderNumber), "Expected Access denied without detail, got " + outcome);
    }
}
