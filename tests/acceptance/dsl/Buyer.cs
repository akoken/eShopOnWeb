using Microsoft.eShopWeb.ApplicationCore.Constants;

namespace Microsoft.eShopWeb.Acceptance.Dsl;

// A signed-in shopper. The seeded accounts share the public demo password
// constant, referenced here and never copied as a literal.
public sealed class Buyer
{
    public Buyer(string email)
    {
        Email = email;
    }

    public string Email { get; }

    public string Password => AuthorizationConstants.DEFAULT_PASSWORD;

    public override string ToString() => Email;
}

// The seeded users of src/Infrastructure/Identity/AppIdentityDbContextSeed.cs.
public static class Buyers
{
    public static readonly Buyer DemoUser = new Buyer("demouser@microsoft.com");

    public static readonly Buyer Admin = new Buyer("admin@microsoft.com");
}
