using Microsoft.eShopWeb.Acceptance.Drivers;

namespace Microsoft.eShopWeb.Acceptance.Dsl;

// Layer 2 - internal DSL. Domain vocabulary only; never imports a transport.
public sealed class AcceptanceDsl
{
    private readonly IAcceptanceDriver _driver;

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
}
