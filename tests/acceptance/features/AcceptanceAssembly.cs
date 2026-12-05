using Microsoft.eShopWeb.Acceptance.Drivers;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Microsoft.eShopWeb.Acceptance.Features;

// Stops the in-process SUT, if a test started one, once every test has run.
[TestClass]
public static class AcceptanceAssembly
{
    [AssemblyCleanup]
    public static void StopInProcessSut()
    {
        HttpDriver.ShutdownInProcessSut();
    }
}
