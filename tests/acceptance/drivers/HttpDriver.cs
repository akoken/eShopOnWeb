using System;
using System.Collections.Generic;
using System.Net.Http;   // the one forbidden import lives ONLY in the driver layer

namespace Microsoft.eShopWeb.Acceptance.Drivers;

// The ONLY class in acceptance/ allowed to import an HTTP client. Sibling
// drivers (CliDriver via System.Diagnostics.Process, a browser driver via
// Playwright/Selenium) live here too - never in dsl/ or features/.
public sealed class HttpDriver : IAcceptanceDriver
{
    private readonly HttpClient _client = new HttpClient();
    private readonly string _baseUrl;

    public HttpDriver(string baseUrl)
    {
        _baseUrl = baseUrl;
    }

    // "" is the base URL exactly as given (a readiness URL such as /health or
    // /health/ is fetched as written); a relative target is joined to the base
    // with any trailing "/" dropped, so "/x" never becomes "//x".
    private string Resolve(string target)
    {
        if (target.Length == 0) return _baseUrl;
        if (target.StartsWith("http")) return target;
        return _baseUrl.TrimEnd('/') + target;
    }

    public Result Fetch(string target)
    {
        var url = Resolve(target);
        var response = _client.GetAsync(url).GetAwaiter().GetResult();
        var status = (int)response.StatusCode;
        var observation = new Dictionary<string, object>
        {
            ["kind"] = "http",
            ["status"] = status,
            ["body"] = response.Content.ReadAsStringAsync().GetAwaiter().GetResult(),
        };
        return new Result(status >= 200 && status < 300, observation);
    }

    public Result Exec(string action, IReadOnlyDictionary<string, object> parameters)
    {
        object pathValue;
        var path = parameters.TryGetValue("path", out pathValue) && pathValue != null
            ? pathValue.ToString()
            : "/";
        var url = Resolve(path);
        var method = new HttpMethod(action.ToUpperInvariant());
        var request = new HttpRequestMessage(method, url);
        object body;
        if (parameters.TryGetValue("body", out body) && body != null)
        {
            request.Content = new StringContent(body.ToString(), System.Text.Encoding.UTF8, "application/json");
        }
        var response = _client.SendAsync(request).GetAwaiter().GetResult();
        var status = (int)response.StatusCode;
        var observation = new Dictionary<string, object>
        {
            ["kind"] = "http",
            ["status"] = status,
            ["action"] = action,
            ["body"] = response.Content.ReadAsStringAsync().GetAwaiter().GetResult(),
        };
        return new Result(status >= 200 && status < 300, observation);
    }
}
