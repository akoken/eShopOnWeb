using System;
using System.Net.Http;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.eShopWeb.Web.Interfaces;

namespace Microsoft.eShopWeb.Acceptance.Drivers;

// Hosts the Web app in-process (TestServer) for acceptance runs that have no
// AURA_ACCEPTANCE_BASE_URL. The Development environment selects the project's
// own in-memory stores (src/Web/appsettings.Development.json) and the startup
// seed, so a run needs no external database or running server.
internal static class InProcessSut
{
    private const string SutEnvironment = "Development";
    private static readonly Uri SutBaseAddress = new Uri("https://localhost");

    // One host per test process, created on first use; Lazy<T> is thread-safe.
    private static readonly Lazy<SutFactory> Factory = new Lazy<SutFactory>(() => new SutFactory());

    // Every call returns a client with its own cookie jar, so each buyer keeps
    // an independent signed-in session.
    public static HttpClient CreateClient()
    {
        return Factory.Value.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = true,
            HandleCookies = true,
            BaseAddress = SutBaseAddress,
        });
    }

    public static void Shutdown()
    {
        if (Factory.IsValueCreated)
        {
            Factory.Value.Dispose();
        }
    }

    private sealed class SutFactory : WebApplicationFactory<IBasketViewModelService>
    {
        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            builder.UseEnvironment(SutEnvironment);
        }
    }
}
