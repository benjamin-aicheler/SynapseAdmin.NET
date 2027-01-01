using System.Collections.Concurrent;
using Microsoft.AspNetCore.Hosting.Server;
using Microsoft.AspNetCore.Hosting.Server.Features;
using Microsoft.Extensions.FileProviders;
using Microsoft.Playwright;

namespace SynapseAdmin.Demo.Snapshot;

/// <summary>
/// Opens every page of the generated site the way GitHub Pages serves it, under the repository's name, and reports dead
/// links, missing files, script errors, loading or enabled controls, and requests to other servers.
/// </summary>
internal static class SiteChecker
{
    private const string BasePath = "/SynapseAdmin.NET";
    private const int ParallelPages = 4;

    private const string Inspect = """
        () => ({
            links: [...document.querySelectorAll('a[href]')].map(a => a.href),
            problems: [
                document.querySelector('.demo-banner') ? null : 'no demo banner',
                document.querySelector('.mud-progress-circular, .mud-progress-linear, .mud-table-loading, .mud-skeleton') ? 'still loading' : null,
                document.querySelector('button:not(:disabled):not([data-demo-menu]), input:not(:disabled), textarea:not(:disabled)') ? 'an enabled control' : null,
                [...document.querySelectorAll('.mud-tab-active')].some(t => t.href !== location.href) ? 'the content of another tab' : null,
                [...document.images].some(i => !i.getAttribute('src')) ? 'an image without a source' : null
            ].filter(p => p)
        })
        """;

    private sealed record PageState(string[] Links, string[] Problems)
    {
        public PageState() : this([], []) { }
        public string[] Links { get; set; } = Links;
        public string[] Problems { get; set; } = Problems;
    }

    public static async Task<IReadOnlyCollection<string>> RunAsync(IBrowser browser, string siteFolder)
    {
        var folders = Directory.EnumerateFiles(siteFolder, "index.html", SearchOption.AllDirectories)
            .Select(file => Path.GetRelativePath(siteFolder, Path.GetDirectoryName(file)!).Replace('\\', '/'))
            .Select(folder => folder == "." ? "" : folder).ToList();
        var builder = WebApplication.CreateSlimBuilder();
        builder.Logging.ClearProviders();
        await using var server = builder.Build();
        server.Urls.Add("http://127.0.0.1:0");
        server.UseFileServer(new FileServerOptions { FileProvider = new PhysicalFileProvider(Path.GetFullPath(siteFolder)), RequestPath = BasePath });
        await server.StartAsync();
        var origin = server.Services.GetRequiredService<IServer>().Features.Get<IServerAddressesFeature>()!.Addresses.First();
        var root = $"{origin}{BasePath}/";

        var problems = new ConcurrentBag<string>();
        var known = folders.Select(folder => folder.Length == 0 ? root : $"{root}{folder}/").ToHashSet(StringComparer.Ordinal);
        await using var context = await browser.NewContextAsync();
        await Parallel.ForEachAsync(folders, new ParallelOptions { MaxDegreeOfParallelism = ParallelPages }, async (folder, _) =>
        {
            var page = await context.NewPageAsync();
            page.Request += (_, request) =>
            {
                if (!request.Url.StartsWith(root, StringComparison.Ordinal) && !request.Url.StartsWith("data:", StringComparison.Ordinal)) problems.Add($"/{folder}: requests {request.Url}");
            };
            page.Response += (_, response) =>
            {
                if (response.Status >= 400) problems.Add($"/{folder}: {response.Status} for {response.Url}");
            };
            page.PageError += (_, error) => problems.Add($"/{folder}: script error {error}");
            await page.GotoAsync(folder.Length == 0 ? root : $"{root}{folder}/");

            var state = await page.EvaluateAsync<PageState>(Inspect);
            foreach (var problem in state.Problems) problems.Add($"/{folder}: {problem}");
            foreach (var link in state.Links.Where(link => link.StartsWith(origin, StringComparison.Ordinal) && !known.Contains(link))) problems.Add($"/{folder}: dead link {link}");
            await page.CloseAsync();
        });
        return problems.Distinct().Order(StringComparer.Ordinal).ToList();
    }
}
