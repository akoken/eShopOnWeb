using System;
using System.Collections.Generic;
using System.Net;
using System.Net.Http;   // the one forbidden import lives ONLY in the driver layer
using System.Text.RegularExpressions;

namespace Microsoft.eShopWeb.Acceptance.Drivers;

// The ONLY class in acceptance/ allowed to import an HTTP client. Sibling
// drivers (CliDriver via System.Diagnostics.Process, a browser driver via
// Playwright/Selenium) live here too - never in dsl/ or features/.
//
// Named sessions: every Exec call may carry a "session" parameter; each
// session owns its own HttpClient and therefore its own cookie jar, so two
// buyers can be signed in side by side. Fetch uses the anonymous session.
public sealed class HttpDriver : IAcceptanceDriver, IDisposable
{
    // Exec actions.
    public const string GetAction = "get";
    public const string SignInAction = "sign-in";
    public const string SubmitFormAction = "submit-form";

    // Exec parameter names.
    public const string SessionParameter = "session";
    public const string PathParameter = "path";
    public const string TargetParameter = "target";
    public const string FieldsParameter = "fields";
    public const string CarryHiddenInputsParameter = "carryHiddenInputs";
    public const string EmailParameter = "email";
    public const string PasswordParameter = "password";

    // Observation keys.
    public const string StatusKey = "status";
    public const string PathKey = "path";
    public const string BodyKey = "body";

    private const string AnonymousSession = "";
    private const string AntiforgeryFieldName = "__RequestVerificationToken";
    private const string LoginPath = "/Identity/Account/Login";
    private const string LoginEmailField = "Input.Email";
    private const string LoginPasswordField = "Input.Password";
    private const string BaseUrlVariable = "AURA_ACCEPTANCE_BASE_URL";

    private static readonly Regex HiddenInputTag =
        new Regex("<input\\b[^>]*\\btype=\"hidden\"[^>]*>", RegexOptions.IgnoreCase | RegexOptions.Compiled);
    private static readonly Regex NameAttribute =
        new Regex("\\bname=\"([^\"]*)\"", RegexOptions.IgnoreCase | RegexOptions.Compiled);
    private static readonly Regex ValueAttribute =
        new Regex("\\bvalue=\"([^\"]*)\"", RegexOptions.IgnoreCase | RegexOptions.Compiled);

    private readonly string _baseUrl;
    private readonly Func<HttpClient> _clientFactory;
    private readonly Dictionary<string, HttpClient> _sessions = new Dictionary<string, HttpClient>();

    // Remote SUT: talks to an already running server at baseUrl.
    public HttpDriver(string baseUrl)
        : this(baseUrl, CreateRemoteClient)
    {
    }

    private HttpDriver(string baseUrl, Func<HttpClient> clientFactory)
    {
        _baseUrl = baseUrl;
        _clientFactory = clientFactory;
    }

    // In-process SUT: hosts the Web app inside the test process.
    public static HttpDriver InProcess()
    {
        return new HttpDriver("/", InProcessSut.CreateClient);
    }

    // The running server named by AURA_ACCEPTANCE_BASE_URL, else the in-process SUT.
    public static HttpDriver FromEnvironment()
    {
        return ForTarget(Environment.GetEnvironmentVariable(BaseUrlVariable));
    }

    // A base URL selects the remote SUT; no base URL selects the in-process SUT.
    public static HttpDriver ForTarget(string baseUrl)
    {
        return string.IsNullOrEmpty(baseUrl) ? InProcess() : new HttpDriver(baseUrl);
    }

    public static void ShutdownInProcessSut()
    {
        InProcessSut.Shutdown();
    }

    public Result Fetch(string target)
    {
        return Observe(Client(AnonymousSession).GetAsync(Resolve(target)).GetAwaiter().GetResult());
    }

    public Result Exec(string action, IReadOnlyDictionary<string, object> parameters)
    {
        var session = Text(parameters, SessionParameter) ?? AnonymousSession;
        switch (action)
        {
            case GetAction:
                return Observe(Client(session).GetAsync(Resolve(Text(parameters, PathParameter) ?? "")).GetAwaiter().GetResult());
            case SignInAction:
                return SignIn(session, Text(parameters, EmailParameter), Text(parameters, PasswordParameter));
            case SubmitFormAction:
                return SubmitForm(session, parameters);
            default:
                return Send(session, action, parameters);
        }
    }

    public void Dispose()
    {
        foreach (var client in _sessions.Values)
        {
            client.Dispose();
        }
        _sessions.Clear();
    }

    // Signs in through the Identity login form. A failed sign-in re-renders the
    // login page, so success is a 2xx answer that left the login path.
    private Result SignIn(string session, string email, string password)
    {
        var fields = new Dictionary<string, string>
        {
            [LoginEmailField] = email,
            [LoginPasswordField] = password,
        };
        var result = PostPageForm(session, LoginPath, LoginPath, fields, false);
        var landedOnLogin = string.Equals((string)result.Observation[PathKey], LoginPath, StringComparison.OrdinalIgnoreCase);
        return new Result(result.Ok && !landedOnLogin, result.Observation);
    }

    // GETs parameters["path"] for its antiforgery token (and, when
    // carryHiddenInputs is true, every other hidden input of the page), merges
    // parameters["fields"], and POSTs the form to parameters["target"]
    // (default: the same path), following redirects.
    private Result SubmitForm(string session, IReadOnlyDictionary<string, object> parameters)
    {
        var page = Text(parameters, PathParameter) ?? "/";
        var target = Text(parameters, TargetParameter) ?? page;
        object fieldsValue;
        var fields = parameters.TryGetValue(FieldsParameter, out fieldsValue) && fieldsValue is IReadOnlyDictionary<string, string> given
            ? given
            : new Dictionary<string, string>();
        object carryValue;
        var carryHiddenInputs = parameters.TryGetValue(CarryHiddenInputsParameter, out carryValue) && carryValue is bool carry && carry;
        return PostPageForm(session, page, target, fields, carryHiddenInputs);
    }

    private Result PostPageForm(string session, string page, string target,
        IReadOnlyDictionary<string, string> fields, bool carryHiddenInputs)
    {
        var client = Client(session);
        var pageResponse = client.GetAsync(Resolve(page)).GetAwaiter().GetResult();
        var pageBody = pageResponse.Content.ReadAsStringAsync().GetAwaiter().GetResult();
        if (!pageResponse.IsSuccessStatusCode)
        {
            return Observe(pageResponse, pageBody);
        }

        var hiddenInputs = HiddenInputs(pageBody);
        var form = new Dictionary<string, string>();
        foreach (var input in hiddenInputs)
        {
            if (carryHiddenInputs || input.Key == AntiforgeryFieldName)
            {
                form[input.Key] = input.Value;
            }
        }
        foreach (var field in fields)
        {
            form[field.Key] = field.Value;
        }

        var response = client.PostAsync(Resolve(target), new FormUrlEncodedContent(form)).GetAwaiter().GetResult();
        return Observe(response);
    }

    // Raw verb (POST, PUT, DELETE, ...) with an optional JSON body.
    private Result Send(string session, string action, IReadOnlyDictionary<string, object> parameters)
    {
        var request = new HttpRequestMessage(new HttpMethod(action.ToUpperInvariant()), Resolve(Text(parameters, PathParameter) ?? "/"));
        var body = Text(parameters, "body");
        if (body != null)
        {
            request.Content = new StringContent(body, System.Text.Encoding.UTF8, "application/json");
        }
        var result = Observe(Client(session).SendAsync(request).GetAwaiter().GetResult());
        result.Observation["action"] = action;
        return result;
    }

    // First occurrence wins: a page repeats the antiforgery token once per form.
    private static Dictionary<string, string> HiddenInputs(string html)
    {
        var inputs = new Dictionary<string, string>();
        foreach (Match tag in HiddenInputTag.Matches(html))
        {
            var name = NameAttribute.Match(tag.Value);
            var value = ValueAttribute.Match(tag.Value);
            if (name.Success && !inputs.ContainsKey(name.Groups[1].Value))
            {
                inputs[name.Groups[1].Value] = value.Success ? WebUtility.HtmlDecode(value.Groups[1].Value) : "";
            }
        }
        return inputs;
    }

    private HttpClient Client(string session)
    {
        HttpClient client;
        if (!_sessions.TryGetValue(session, out client))
        {
            client = _clientFactory();
            _sessions[session] = client;
        }
        return client;
    }

    private static HttpClient CreateRemoteClient()
    {
        var handler = new HttpClientHandler
        {
            AllowAutoRedirect = true,
            UseCookies = true,
            CookieContainer = new CookieContainer(),
        };
        return new HttpClient(handler);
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

    private static Result Observe(HttpResponseMessage response)
    {
        return Observe(response, response.Content.ReadAsStringAsync().GetAwaiter().GetResult());
    }

    // "path" is the path of the final request after redirects.
    private static Result Observe(HttpResponseMessage response, string body)
    {
        var status = (int)response.StatusCode;
        var finalUri = response.RequestMessage?.RequestUri;
        var observation = new Dictionary<string, object>
        {
            ["kind"] = "http",
            [StatusKey] = status,
            [PathKey] = finalUri == null ? "" : finalUri.AbsolutePath,
            [BodyKey] = body,
        };
        return new Result(status >= 200 && status < 300, observation);
    }

    private static string Text(IReadOnlyDictionary<string, object> parameters, string name)
    {
        object value;
        return parameters != null && parameters.TryGetValue(name, out value) && value != null ? value.ToString() : null;
    }
}
