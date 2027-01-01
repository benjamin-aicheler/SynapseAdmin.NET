using System.Net;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using SynapseAdmin.Demo.Data;
using SynapseAdmin.Demo.Host;
using SynapseAdmin.Interfaces;
using Xunit;

namespace SynapseAdmin.Demo.Tests;

public class DemoHostTests
{
    [Fact]
    public async Task EveryRequestAndCircuit_IsSignedIn()
    {
        await using var factory = new DemoAppFactory();
        using var client = factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });

        using var page = await client.GetAsync("/");
        // [Authorize]: only a signed-in request gets the picture.
        using var avatar = await client.GetAsync("/Media/Avatar?mxc=mxc%3A%2F%2Fexample.org%2Favatar-alice");
        await using var scope = factory.Services.CreateAsyncScope();
        var authState = scope.ServiceProvider.GetRequiredService<IMatrixAuthStateService>();

        Assert.Equal(HttpStatusCode.OK, page.StatusCode);
        Assert.Equal(HttpStatusCode.OK, avatar.StatusCode);
        Assert.True((await authState.GetAuthenticationStateAsync()).User.Identity!.IsAuthenticated);
        Assert.Equal(SampleData.AdminId, authState.GetUserId());
    }

    /// <summary>AC-35: the sample data uses reserved names and addresses only.</summary>
    [Fact]
    public void SampleData_UsesReservedServersAndAddresses()
    {
        var data = new SampleData();
        var ids = data.Users.Select(u => u.Name).Concat(data.Rooms.SelectMany(r => r.Members)).Concat(data.Media.Select(m => m.Mxc.Replace("mxc://", ":").Split('/')[0]));
        var servers = ids.Select(id => id[(id.IndexOf(':') + 1)..]).Concat(data.Destinations.Select(d => d.Destination));
        var addresses = data.Users.SelectMany(u => data.DevicesOf(u.Name).Devices).Select(d => d.LastSeenIp!).ToList();

        Assert.All(servers, server => Assert.Matches(new Regex(@"(^|\.)example\.(org|com|net)$"), server));
        Assert.NotEmpty(addresses);
        // RFC 5737
        Assert.All(addresses, ip => Assert.Matches(new Regex(@"^(192\.0\.2|198\.51\.100|203\.0\.113)\.\d+$"), ip));
    }
}
