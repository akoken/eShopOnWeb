using Microsoft.eShopWeb.Acceptance.Drivers;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Microsoft.eShopWeb.Acceptance.Features;

// Acceptance gate rule: a scenario that is skipped instead of run must not
// let the gate pass. MSTest reports an [Ignore]d test as skipped and exits 0,
// so this guard turns any skipped scenario into a failing run.
// (Inconclusive and empty runs are failed by acceptance.runsettings.)
[TestClass]
public class AcceptanceGateGuardTests
{
    [TestMethod]
    public void NoAcceptanceScenarioIsSkipped()
    {
        var skipped = ScenarioInventory.SkippedScenarios();

        Assert.AreEqual(0, skipped.Count, "Skipped acceptance scenarios: " + string.Join(", ", skipped));
    }
}
