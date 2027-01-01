using System.Collections.Concurrent;
using System.Text;
using System.Threading.Channels;
using Microsoft.Playwright;
using SynapseAdmin.Demo.Data;

namespace SynapseAdmin.Demo.Snapshot;

/// <summary>
/// Opens the app's pages in a browser, starting at the dashboard and following their links, and saves each page and each
/// of its tabs as static HTML.
/// </summary>
internal sealed class SiteGenerator(IBrowser browser, Uri appUrl, SitePaths paths, string outputFolder)
{
    public const string RepositoryUrl = "https://github.com/benjamin-aicheler/SynapseAdmin.NET";

    private const int ParallelPages = 4;

    // Wide enough for MudBlazor's desktop layout with an open menu.
    private static readonly ViewportSize Viewport = new() { Width = 1400, Height = 1000 };

    // Rendered, nothing loading, and no change for 300 ms.
    private const string IsSettled = """
        () => {
            const html = document.querySelector('.mud-main-content')?.innerText.trim() ? document.body.innerHTML : '';
            const loading = document.querySelector('.mud-progress-circular, .mud-progress-linear, .mud-table-loading, .mud-skeleton');
            const now = performance.now();
            if (!html || loading || window.demoHtml !== html) { window.demoHtml = html; window.demoSince = now; return false; }
            return now - window.demoSince > 300;
        }
        """;

    private const string FindErrors = """
        () => [...document.querySelectorAll('.mud-snackbar, [class*="mud-alert-"][class*="-error"], .blazor-error-boundary')].map(e => e.innerText)
            .concat(getComputedStyle(document.querySelector('#blazor-error-ui')).display === 'none' ? [] : ['Unhandled error'])
        """;

    private const string FindLinks = "() => [...document.querySelectorAll('[href]')].map(e => e.getAttribute('href')).concat([...document.querySelectorAll('img[src], source[src]')].map(e => e.getAttribute('src')))";

    private readonly string _script = ReadAsset("snapshot.js");
    private readonly ConcurrentDictionary<string, string> _pages = new();
    private readonly ConcurrentDictionary<string, Lazy<Task>> _assets = new();
    private readonly Channel<string> _queue = Channel.CreateUnbounded<string>();
    private int _open;

    /// <summary>Generates the site and returns the folder of every saved page.</summary>
    public async Task<IReadOnlyCollection<string>> RunAsync()
    {
        foreach (var asset in new[] { "demo.css", "demo.js" }) await WriteAsync($"assets/{asset}", ReadAsset(asset));
        // Pages doesn't need Jekyll, which would skip files and folders that start with an underscore.
        await WriteAsync(".nojekyll", "");

        Enqueue("/", "");
        await Task.WhenAll(Enumerable.Range(0, ParallelPages).Select(async _ =>
        {
            await using var context = await browser.NewContextAsync(new() { Locale = "en-US", TimezoneId = "UTC", ViewportSize = Viewport, ReducedMotion = ReducedMotion.Reduce });
            // The app's web font: the demo doesn't use it.
            await context.RouteAsync(url => !url.StartsWith(appUrl.ToString(), StringComparison.Ordinal) && !url.StartsWith("data:", StringComparison.Ordinal), route => route.AbortAsync());
            await foreach (var url in _queue.Reader.ReadAllAsync())
            {
                try
                {
                    await CaptureAsync(context, url, paths.ToFolder(url)!);
                }
                catch (Exception ex)
                {
                    _queue.Writer.TryComplete(new InvalidOperationException($"Capturing {url} failed: {ex.Message}", ex));
                    throw;
                }
                if (Interlocked.Decrement(ref _open) == 0) _queue.Writer.TryComplete();
            }
        }));
        return [.. _pages.Keys];
    }

    private void Enqueue(string url, string folder)
    {
        if (!_pages.TryAdd(folder, url)) return;
        Interlocked.Increment(ref _open);
        _queue.Writer.TryWrite(url);
    }

    private async Task CaptureAsync(IBrowserContext context, string url, string folder)
    {
        var page = await context.NewPageAsync();
        await page.GotoAsync(new Uri(appUrl, url).ToString(), new() { WaitUntil = WaitUntilState.DOMContentLoaded });
        await SettleAsync(page);

        var tabs = page.Locator(".mud-tab");
        var titles = await tabs.AllInnerTextsAsync();
        var folders = titles.Count == 0 ? [folder] : titles.Select((title, i) => SitePaths.ToTabFolder(folder, i, title.Trim())).ToArray();
        for (var i = 0; i < folders.Length; i++)
        {
            if (i > 0)
            {
                await tabs.Nth(i).ClickAsync();
                // The circuit switches the tab; until then the page shows the previous one.
                await page.WaitForFunctionAsync("i => document.querySelectorAll('.mud-tab')[i].classList.contains('mud-tab-active')", i);
                await SettleAsync(page);
            }
            await SaveAsync(page, folders[i], folders);
        }
        await page.CloseAsync();
    }

    private static async Task SettleAsync(IPage page)
    {
        await page.WaitForFunctionAsync(IsSettled, null, new() { PollingInterval = 100, Timeout = 30_000 });
        var errors = await page.EvaluateAsync<string[]>(FindErrors);
        if (errors.Length > 0) throw new InvalidOperationException($"The page shows an error: {string.Join(" | ", errors)}");
    }

    private async Task SaveAsync(IPage page, string folder, string[] tabFolders)
    {
        var links = new Dictionary<string, string>();
        foreach (var url in (await page.EvaluateAsync<string[]>(FindLinks)).Distinct())
        {
            if (await ResolveAsync(url, folder) is { } target) links[url] = target;
        }

        var html = await page.EvaluateAsync<string>(_script, new
        {
            links,
            tabs = tabFolders.Select(tab => SitePaths.ToRelativeLink(folder, tab)).ToArray(),
            root = SitePaths.ToRelativeLink(folder, ""),
            repository = RepositoryUrl
        });
        _pages.TryAdd(folder, page.Url);
        await WriteAsync(Path.Combine(folder, "index.html"), html);
    }

    /// <summary>The static site's link for one of the app's URLs, or <c>null</c> if the demo doesn't have its target.</summary>
    private async Task<string?> ResolveAsync(string url, string folder)
    {
        if (url.StartsWith("http", StringComparison.Ordinal)) return null;
        // A download would hand out a drawing under another file's name.
        if (url.StartsWith("/Media/Download", StringComparison.Ordinal)) return null;
        if (SitePaths.MediaIdOf(url) is { } mediaId)
        {
            return await AssetAsync($"media/{mediaId}.svg", folder, () => Task.FromResult(Encoding.UTF8.GetBytes(SampleImages.Create(mediaId))));
        }
        if (url.EndsWith(".css", StringComparison.Ordinal) || url.EndsWith(".png", StringComparison.Ordinal))
        {
            return await AssetAsync($"assets/{Path.GetFileName(url)}", folder, async () =>
            {
                using var client = new HttpClient { BaseAddress = appUrl };
                return await client.GetByteArrayAsync(url);
            });
        }
        if (paths.ToFolder(url) is not { } target) return null;
        Enqueue($"/{url.TrimStart('/')}", target);
        return SitePaths.ToRelativeLink(folder, target);
    }

    private async Task<string> AssetAsync(string path, string folder, Func<Task<byte[]>> read)
    {
        await _assets.GetOrAdd(path, _ => new Lazy<Task>(async () => await WriteAsync(path, await read()))).Value;
        return SitePaths.ToRelativeLink(folder, path, isFile: true);
    }

    private Task WriteAsync(string path, string text) => WriteAsync(path, Encoding.UTF8.GetBytes(text));

    private async Task WriteAsync(string path, byte[] content)
    {
        var file = Path.Combine(outputFolder, path);
        Directory.CreateDirectory(Path.GetDirectoryName(file)!);
        await File.WriteAllBytesAsync(file, content);
    }

    private static string ReadAsset(string name)
    {
        using var reader = new StreamReader(typeof(SiteGenerator).Assembly.GetManifestResourceStream(name)!);
        return reader.ReadToEnd();
    }
}
