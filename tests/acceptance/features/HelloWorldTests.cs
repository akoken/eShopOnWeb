using System;
using Microsoft.eShopWeb.Acceptance.Drivers;
using Microsoft.eShopWeb.Acceptance.Dsl;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Microsoft.eShopWeb.Acceptance.Features;

// Bootstrap smoke - proves the 4 layers wire together. Future briefs
// replace this with real AC-XXX annotated scenarios.
[TestClass]
public class HelloWorldTests
{
    // Unset: the http driver fails the test (the app must be running).
    private static readonly string BaseUrl =
        Environment.GetEnvironmentVariable("AURA_ACCEPTANCE_BASE_URL");

    // AC-000: bootstrap smoke
    [TestMethod]
    public void LandingPageReturns200()
    {
        var dsl = new AcceptanceDsl(DriverFactory.AcceptanceDriver(BaseUrl));
        Assert.IsTrue(dsl.LandingPageLoads());
    }
}
