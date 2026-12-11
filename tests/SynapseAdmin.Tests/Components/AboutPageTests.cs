using System.Net;
using Bunit;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;
using SynapseAdmin.Components.Pages;
using SynapseAdmin.Resources;
using Xunit;

namespace SynapseAdmin.Tests.Components;

/// <summary>
/// The About page (#709): it links LibMatrix and ArcaneLibs to their upstream projects and to the forks the app is built
/// from, as THIRD-PARTY-NOTICES.md names them, and leaves the full list of third-party components, with their copyright
/// notices and licenses, to that file.
/// </summary>
public sealed class AboutPageTests : DetailPageTestBase
{
    [Fact]
    public void LinksUpstreamProjectsForksSourceAndNotices()
    {
        var cut = Render<About>();

        var links = cut.FindAll("a").ToDictionary(a => a.GetAttribute("href")!, a => a);
        foreach (var url in new[]
                 {
                     About.LibMatrixUrl, About.LibMatrixForkUrl, About.ArcaneLibsUrl, About.ArcaneLibsForkUrl,
                     About.SourceCodeUrl, About.ThirdPartyNoticesUrl
                 })
        {
            Assert.True(links.TryGetValue(url, out var link), $"No link to {url}.");
            Assert.Equal("_blank", link.GetAttribute("target"));
        }

        Assert.Equal("benjamin-aicheler/LibMatrix", links[About.LibMatrixForkUrl].TextContent);
        Assert.Equal("benjamin-aicheler/ArcaneLibs", links[About.ArcaneLibsForkUrl].TextContent);
        Assert.Equal("THIRD-PARTY-NOTICES.md", links[About.ThirdPartyNoticesUrl].TextContent);
    }

    [Fact]
    public void ShowsLocalizedTextsInsteadOfAComponentList()
    {
        var l = Services.GetRequiredService<IStringLocalizer<SharedResources>>();

        var markup = WebUtility.HtmlDecode(Render<About>().Markup);

        Assert.Equal(2, CountOf(markup, l["BuiltFromFork"].Value));
        Assert.Contains(l["ThirdPartyNoticesIntro"].Value, markup);
        Assert.DoesNotContain("Licensed under", markup);
        Assert.DoesNotContain("GitHub Repository", markup);
    }

    /// <summary>
    /// The page's upstream and fork links are the ones THIRD-PARTY-NOTICES.md gives, so the two don't drift apart again.
    /// </summary>
    [Fact]
    public void LinksMatchThirdPartyNotices()
    {
        var notices = File.ReadAllText(Path.Combine(FindRepositoryRoot(), "THIRD-PARTY-NOTICES.md"));

        Assert.Contains($"<{About.LibMatrixUrl}>", notices);
        Assert.Contains($"<{About.LibMatrixForkRepositoryUrl}> (branch `{About.LibMatrixForkBranch}`)", notices);
        Assert.Contains($"<{About.ArcaneLibsUrl}>", notices);
        Assert.Contains($"<{About.ArcaneLibsForkUrl}>", notices);
        Assert.Contains($"<{About.SourceCodeUrl}>", notices);
    }

    private static int CountOf(string text, string value)
    {
        var count = 0;
        for (var index = text.IndexOf(value, StringComparison.Ordinal); index >= 0; index = text.IndexOf(value, index + value.Length, StringComparison.Ordinal))
        {
            count++;
        }

        return count;
    }

    private static string FindRepositoryRoot()
    {
        for (var directory = new DirectoryInfo(AppContext.BaseDirectory); directory != null; directory = directory.Parent)
        {
            if (File.Exists(Path.Combine(directory.FullName, "SynapseAdmin.NET.slnx")))
            {
                return directory.FullName;
            }
        }

        throw new InvalidOperationException($"No SynapseAdmin.NET.slnx above {AppContext.BaseDirectory}: the notices check needs the repository.");
    }
}
