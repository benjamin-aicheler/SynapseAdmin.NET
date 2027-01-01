using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using SynapseAdmin.Demo.Data;
using SynapseAdmin.Interfaces;

namespace SynapseAdmin.Demo.Host;

/// <summary>
/// The real app with the demo's session and sample data. Only this project replaces these services: the app has no
/// demo switch, so its Docker image can't be started without a login (#740).
/// </summary>
public sealed class DemoAppFactory : WebApplicationFactory<global::Program>
{
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseSolutionRelativeContentRoot("src/SynapseAdmin", AppContext.BaseDirectory, "*.slnx");
        builder.UseSetting("Serilog:MinimumLevel:Default", "Warning");
        builder.ConfigureTestServices(services =>
        {
            services.AddDataProtection().UseEphemeralDataProtectionProvider();
            services.AddSingleton<DemoMatrixGateway>();
            services.AddScoped<IMatrixSessionService, DemoSessionService>();
            services.AddScoped<AuthenticationStateProvider, DemoAuthenticationStateProvider>();
            services.AddAuthentication(options =>
                {
                    options.DefaultScheme = DemoAuthenticationHandler.SchemeName;
                    options.DefaultAuthenticateScheme = DemoAuthenticationHandler.SchemeName;
                    options.DefaultChallengeScheme = DemoAuthenticationHandler.SchemeName;
                })
                .AddScheme<AuthenticationSchemeOptions, DemoAuthenticationHandler>(DemoAuthenticationHandler.SchemeName, null);
        });
    }
}
