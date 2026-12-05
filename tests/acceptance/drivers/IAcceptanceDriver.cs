using System.Collections.Generic;

namespace Microsoft.eShopWeb.Acceptance.Drivers;

// Layer 3 - channel-agnostic driver contract. The ONLY layer allowed to
// import an HTTP client / process spawner / browser library.
public interface IAcceptanceDriver
{
    // Passive retrieval / navigation.
    Result Fetch(string target);

    // Active named domain operation (verb + params).
    Result Exec(string action, IReadOnlyDictionary<string, object> parameters);
}

// Result carrier shared by every driver.
public sealed class Result
{
    public Result(bool ok, IDictionary<string, object> observation)
    {
        Ok = ok;
        Observation = observation;
    }

    public bool Ok { get; }
    public IDictionary<string, object> Observation { get; }
}
