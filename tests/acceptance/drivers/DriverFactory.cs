using System;

namespace Microsoft.eShopWeb.Acceptance.Drivers;

// Resolves the active driver from AURA_ACCEPTANCE_DRIVER (default: the
// seeded shape's channel). Each channel needs its OWN kind of `target` -
// base URL (http), binary path (cli), SUT assembly path (library) - and
// the call site passes exactly one, so overriding the env var to a
// NON-seeded channel also requires a call site that passes that channel's
// target (and a DSL verb for it); the env var alone re-channels nothing.
// The switch ships fully live so that day needs no factory edit.
public static class DriverFactory
{
    public static IAcceptanceDriver AcceptanceDriver(string target)
    {
        var choice = (Environment.GetEnvironmentVariable("AURA_ACCEPTANCE_DRIVER") ?? "http").ToLowerInvariant();
        switch (choice)
        {
            case "http":
                // No base URL fails the test: scenarios run only against the running app.
                return HttpDriver.ForTarget(target);
            case "cli":
                return new CliDriver(target);
            case "library":
                return new LibraryDriver(target);
            default:
                throw new InvalidOperationException(
                    "AURA_ACCEPTANCE_DRIVER=\"" + choice + "\" but no driver is registered for that channel " +
                    "in DriverFactory.AcceptanceDriver. Add a case to the switch.");
        }
    }
}
