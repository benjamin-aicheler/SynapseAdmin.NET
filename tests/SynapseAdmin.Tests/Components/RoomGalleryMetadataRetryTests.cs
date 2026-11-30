using System.Net;
using Bunit;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;
using SynapseAdmin.Components.Shared;
using SynapseAdmin.Interfaces;
using SynapseAdmin.Models;
using SynapseAdmin.Models.ViewModels;
using SynapseAdmin.Resources;
using Xunit;

namespace SynapseAdmin.Tests.Components;

/// <summary>
/// Issue #623: a metadata lookup that fails may succeed later, unlike one that finds no metadata. The gallery hides and
/// counts a failed item for the rest of the filter pass, looks it up once more on the next filter change or on Retry,
/// and never repeats a lookup that found nothing (SPEC.md AC-10).
/// </summary>
public class RoomGalleryMetadataRetryTests : DetailPageTestBase
{
    private const string Needle = "needle.png";

    private enum Outcome { Text, Image, NoMetadata, Fail }

    /// <summary>Every metadata lookup batch, in call order.</summary>
    private readonly List<List<string>> _batches = [];

    /// <summary>
    /// Scripted answers per MXC URI, one per lookup; the last one repeats. An item without a script is a text file.
    /// </summary>
    private readonly Dictionary<string, Queue<Outcome>> _script = new(StringComparer.Ordinal);

    public RoomGalleryMetadataRetryTests()
    {
        Services.AddSingleton(Stub.Create<IRoomService>(s => s.On(nameof(IRoomService.GetMediaMetadataBatchAsync), args =>
        {
            var ids = (List<string>)args[0]!;
            _batches.Add([.. ids]);
            return Task.FromResult(OperationResult<List<RoomMediaItemViewModel>>.Ok(ids.Select(Answer).ToList()));
        })));
    }

    private RoomMediaItemViewModel Answer(string id)
    {
        var outcome = Outcome.Text;
        if (_script.TryGetValue(id, out var queue))
        {
            outcome = queue.Count > 1 ? queue.Dequeue() : queue.Peek();
        }
        return outcome switch
        {
            Outcome.Image => new RoomMediaItemViewModel { MediaId = id, MediaType = "image/png", UploadName = Needle },
            Outcome.NoMetadata => new RoomMediaItemViewModel { MediaId = id },
            Outcome.Fail => new RoomMediaItemViewModel { MediaId = id, MetadataLookupFailed = true },
            _ => new RoomMediaItemViewModel { MediaId = id, MediaType = "text/plain", UploadName = "doc.txt" }
        };
    }

    private void Script(string id, params Outcome[] outcomes) => _script[id] = new Queue<Outcome>(outcomes);

    private IStringLocalizer<SharedResources> L => Services.GetRequiredService<IStringLocalizer<SharedResources>>();

    private static string Mxc(int i) => $"mxc://hs/m{i:D3}";

    private static List<string> Range(int from, int to) => Enumerable.Range(from, to - from + 1).Select(Mxc).ToList();

    private int LookupsOf(string id) => _batches.Count(b => b.Contains(id));

    /// <summary><paramref name="count"/> local items, then <paramref name="remote"/>; the gallery starts on All sources.</summary>
    private async Task<IRenderedComponent<RoomGalleryGrid>> RenderGrid(int count, params string[] remote)
    {
        var cut = Render<RoomGalleryGrid>(p => p
            .Add(x => x.RoomId, "!room:hs")
            .Add(x => x.Media, new RoomMediaViewModel
            {
                Local = Enumerable.Range(1, count).Select(i => new RoomMediaItemViewModel { MediaId = Mxc(i) }).ToList(),
                Remote = remote.Select(id => new RoomMediaItemViewModel { MediaId = id }).ToList()
            }));
        cut.WaitForAssertion(() => Assert.NotEmpty(_batches));
        cut.WaitForAssertion(() => Assert.False(GetField<bool>(cut.Instance, "_isBatchLoading")));
        if (remote.Length > 0) await InvokeHandler(cut, "OnSourceFilterChanged", "all");
        return cut;
    }

    private static string Markup(IRenderedComponent<RoomGalleryGrid> cut) => WebUtility.HtmlDecode(cut.Markup);

    /// <summary>The images the gallery shows, by their alt text (the upload name).</summary>
    private static List<string?> ShownImages(IRenderedComponent<RoomGalleryGrid> cut) =>
        cut.FindAll("img.gallery-img-preview").Select(i => i.GetAttribute("alt")).ToList();

    private string FailedNote(int count) => L["GalleryLookupFailed", count].Value;

    private IEnumerable<AngleSharp.Dom.IElement> RetryButtons(IRenderedComponent<RoomGalleryGrid> cut) =>
        cut.FindAll("button").Where(b => WebUtility.HtmlDecode(b.TextContent).Trim() == L["Retry"].Value);

    /// <summary>Clicks Retry and waits for the whole load it starts, so later lookups would already be recorded.</summary>
    private async Task ClickRetry(IRenderedComponent<RoomGalleryGrid> cut)
    {
        await cut.InvokeAsync(() => RetryButtons(cut).Single().ClickAsync(new MouseEventArgs()))
            .WaitAsync(TimeSpan.FromSeconds(10));
        cut.WaitForAssertion(() => Assert.False(GetField<bool>(cut.Instance, "_isBatchLoading")));
    }

    /// <summary>
    /// The issue's scenario: the unfiltered first page's lookup of an item fails (503), and a later one would find an
    /// image. Selecting Images looks the item up once more and shows it.
    /// </summary>
    [Fact]
    public async Task Unfiltered_FailedLookup_IsLookedUpAgain_WhenATypeFilterNeedsIt()
    {
        Script(Mxc(2), Outcome.Fail, Outcome.Image);
        var cut = await RenderGrid(3);
        Assert.Contains(FailedNote(1), Markup(cut));

        await InvokeHandler(cut, "OnTypeFilterChanged", "image");
        cut.Render();

        Assert.Equal([Needle], ShownImages(cut));
        Assert.Equal([Range(1, 3), [Mxc(2)]], _batches);
        Assert.DoesNotContain(FailedNote(1), Markup(cut));
        Assert.DoesNotContain(L["GalleryUnknownTypeHidden", 1].Value, Markup(cut));
    }

    /// <summary>A lookup that finds no metadata (uncached remote media) is an answer: it is never repeated.</summary>
    [Fact]
    public async Task NoMetadata_IsNeverLookedUpAgain()
    {
        const string Uncached = "mxc://other.org/uncached";
        Script(Uncached, Outcome.NoMetadata);
        var cut = await RenderGrid(2, Uncached);

        foreach (var filter in new[] { "image", "video", "all", "image" })
        {
            await InvokeHandler(cut, "OnTypeFilterChanged", filter);
        }
        cut.Render();

        Assert.Equal(1, LookupsOf(Uncached));
        Assert.Contains(L["GalleryUnknownTypeHidden", 1].Value, Markup(cut));
        Assert.DoesNotContain(FailedNote(1), Markup(cut));
        Assert.Empty(RetryButtons(cut));
    }

    /// <summary>
    /// Under a type filter, an item whose lookup fails is hidden and counted as not checked, not as unknown type.
    /// Retry looks it up once more and shows it.
    /// </summary>
    [Fact]
    public async Task TypeFilter_FailedLookup_IsHiddenAndCounted_ThenRetryShowsIt()
    {
        Script(Mxc(21), Outcome.Fail, Outcome.Image);
        var cut = await RenderGrid(21);

        await InvokeHandler(cut, "OnTypeFilterChanged", "image");
        cut.Render();

        Assert.Empty(ShownImages(cut));
        Assert.Contains(FailedNote(1), Markup(cut));
        Assert.DoesNotContain(L["GalleryUnknownTypeHidden", 1].Value, Markup(cut));
        Assert.Single(RetryButtons(cut));

        await ClickRetry(cut);

        Assert.Equal([Needle], ShownImages(cut));
        Assert.Equal(2, LookupsOf(Mxc(21)));
        Assert.DoesNotContain(FailedNote(1), Markup(cut));
        Assert.Empty(RetryButtons(cut));
    }

    /// <summary>An item that keeps failing is looked up once per Retry click, never in a loop.</summary>
    [Fact]
    public async Task PersistentFailure_EachRetryLooksItUpOnce()
    {
        Script(Mxc(21), Outcome.Fail);
        var cut = await RenderGrid(21);
        await InvokeHandler(cut, "OnTypeFilterChanged", "image");
        Assert.Equal(1, LookupsOf(Mxc(21)));

        await ClickRetry(cut);
        Assert.Equal(2, LookupsOf(Mxc(21)));

        await ClickRetry(cut);
        Assert.Equal(3, LookupsOf(Mxc(21)));
        Assert.Contains(FailedNote(1), Markup(cut));
    }

    /// <summary>
    /// Failed lookups count toward the per-load limit of 5 batches of 20, and "Check more" continues with unchecked
    /// items, not with the failed ones.
    /// </summary>
    [Fact]
    public async Task FailedLookups_KeepTheBatchLimit_AndCheckMoreSkipsThem()
    {
        foreach (var id in Range(21, 150)) Script(id, Outcome.Fail);
        var cut = await RenderGrid(150);

        await InvokeHandler(cut, "OnTypeFilterChanged", "image");

        Assert.Equal([Range(1, 20), Range(21, 40), Range(41, 60), Range(61, 80), Range(81, 100), Range(101, 120)], _batches);
        Assert.True(GetField<bool>(cut.Instance, "_lookupCapReached"));

        var checkMore = cut.FindAll("button").Single(b => WebUtility.HtmlDecode(b.TextContent).Trim() == L["GalleryCheckMore"].Value);
        await cut.InvokeAsync(() => checkMore.ClickAsync(new MouseEventArgs())).WaitAsync(TimeSpan.FromSeconds(10));
        cut.WaitForAssertion(() => Assert.False(GetField<bool>(cut.Instance, "_isBatchLoading")));

        Assert.Equal([Range(121, 140), Range(141, 150)], _batches.Skip(6));
        Assert.Contains(FailedNote(130), Markup(cut));
    }
}
