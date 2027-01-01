using System.Diagnostics;
using Microsoft.Playwright;
using SynapseAdmin.Demo.Data;
using SynapseAdmin.Demo.Host;
using SynapseAdmin.Demo.Snapshot;

namespace SynapseAdmin.Demo;

/// <summary>
/// Generates the static demo site: <c>dotnet run --project demo/SynapseAdmin.Demo -- &lt;output folder&gt;</c>. With
/// <c>--quick</c>, only a few users and rooms and one event get a page, to check a change to the demo. <c>check</c>
/// only checks a generated site.
/// </summary>
internal static class DemoSite
{
    private static async Task<int> Main(string[] args)
    {
        if (args is ["install-browser"]) return Microsoft.Playwright.Program.Main(["install", "--with-deps", "--only-shell", "chromium"]);
        if (args is ["check", var folder]) return await CheckAsync(folder);
        var quick = args is [_, "--quick"];
        if (args.Length == 0 || (args.Length > 1 && !quick))
        {
            Console.Error.WriteLine("Usage: SynapseAdmin.Demo <output folder> [--quick] | check <folder> | install-browser");
            return 2;
        }

        var output = Path.GetFullPath(args[0]);
        if (Directory.Exists(output) && Directory.EnumerateFileSystemEntries(output).Any())
        {
            Console.Error.WriteLine($"{output} is not empty.");
            return 2;
        }

        // The app writes ./logs relative to the working directory.
        Directory.SetCurrentDirectory(Directory.CreateTempSubdirectory("synapseadmin-demo-").FullName);

        var watch = Stopwatch.StartNew();
        await using var factory = new DemoAppFactory();
        factory.UseKestrel(0);
        factory.StartServer();
        using var playwright = await Playwright.CreateAsync();
        await using var browser = await playwright.Chromium.LaunchAsync();

        var eventIds = new SampleData().Reports.Select(report => report.EventId);
        var paths = quick
            ? new SitePaths(eventIds.Take(1), new HashSet<string> { "@alice:example.org", "!hiking:example.org", "!clubs:example.org" })
            : new SitePaths(eventIds);
        IReadOnlyCollection<string> folders;
        try
        {
            folders = await new SiteGenerator(browser, factory.ClientOptions.BaseAddress, paths, output).RunAsync();
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine(ex.Message);
            return 1;
        }
        Console.WriteLine($"Saved {folders.Count} pages to {output} in {watch.Elapsed.TotalSeconds:F0} s.");

        return await CheckAsync(browser, output);
    }

    private static async Task<int> CheckAsync(string folder)
    {
        using var playwright = await Playwright.CreateAsync();
        await using var browser = await playwright.Chromium.LaunchAsync();
        return await CheckAsync(browser, Path.GetFullPath(folder));
    }

    private static async Task<int> CheckAsync(IBrowser browser, string folder)
    {
        var watch = Stopwatch.StartNew();
        var problems = await SiteChecker.RunAsync(browser, folder);
        foreach (var problem in problems) Console.Error.WriteLine(problem);
        Console.WriteLine($"Site check: {problems.Count} problems, {watch.Elapsed.TotalSeconds:F0} s.");
        return problems.Count == 0 ? 0 : 1;
    }
}
