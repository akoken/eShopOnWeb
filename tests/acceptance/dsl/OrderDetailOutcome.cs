using System.Text.RegularExpressions;

namespace Microsoft.eShopWeb.Acceptance.Dsl;

// What a buyer ended up with after opening an order detail page:
// the final status and path after redirects, and the page body.
public sealed class OrderDetailOutcome
{
    private static readonly Regex PageTitle =
        new Regex("<title>\\s*(.*?)\\s*</title>", RegexOptions.IgnoreCase | RegexOptions.Singleline);

    public OrderDetailOutcome(int status, string finalPath, string body)
    {
        Status = status;
        FinalPath = finalPath;
        Body = body;
    }

    public int Status { get; }

    public string FinalPath { get; }

    public string Body { get; }

    // Used in assertion messages so a red scenario names what it saw.
    public override string ToString()
    {
        var title = PageTitle.Match(Body);
        return "status " + Status + " at " + FinalPath + " (title: " + (title.Success ? title.Groups[1].Value : "none") + ")";
    }
}
