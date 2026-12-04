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
/// and never repeats a lookup that found nothing (SPEC.md AC-10). Issue #654: Retry looks the failed items up where they
/// are, also on a later page, and keeps the pages the gallery shows.
/// </summary>
public class RoomGalleryMetadataRetryTests : DetailPageTestBase
{
    private const string Needle = "needle.png";

    /// <summary>Photo: an image named after its MXC URI, so tests can read the order of the shown images.</summary>
    private enum Outcome { Text, Image, Photo, NoMetadata, Fail }

    /// <summary>Every metadata lookup batch, in call order.</summary>
    private readonly List<List<string>> _batches = [];

    /// <summary>
    /// Scripted answers per MXC URI, one per lookup; the last one repeats. An item without a script is a text file.
    /// </summary>
    private readonly Dictionary<string, Queue<Outcome>> _script = new(StringComparer.Ordinal);

    /// <summary>When set, the next lookup batch answers only once this completes; <see cref="_gateReached"/> says it started.</summary>
    private TaskCompletionSource? _gate;
    private readonly TaskCompletionSource _gateReached = new(TaskCreationOptions.RunContinuationsAsynchronously);

    public RoomGalleryMetadataRetryTests()
    {
        Services.AddSingleton(Stub.Create<IRoomService>(s => s.On(nameof(IRoomService.GetMediaMetadataBatchAsync), args =>
        {
            var ids = (List<string>)args[0]!;
            _batches.Add([.. ids]);
            var result = OperationResult<List<RoomMediaItemViewModel>>.Ok(ids.Select(Answer).ToList());
            var gate = _gate;
            _gate = null;
            if (gate == null) return Task.FromResult(result);
            _gateReached.TrySetResult();
            return AnswerAfter(gate.Task, result);
        })));
    }

    private static async Task<OperationResult<List<RoomMediaItemViewModel>>> AnswerAfter(
        Task gate, OperationResult<List<RoomMediaItemViewModel>> result)
    {
        await gate;
        return result;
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
            Outcome.Photo => new RoomMediaItemViewModel { MediaId = id, MediaType = "image/png", UploadName = id },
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
    private static List<string> ShownImages(IRenderedComponent<RoomGalleryGrid> cut) =>
        cut.FindAll("img.gallery-img-preview").Select(i => i.GetAttribute("alt") ?? string.Empty).ToList();

    private static int Cards(IRenderedComponent<RoomGalleryGrid> cut) => cut.FindAll(".gallery-card").Count;

    /// <summary>Scrolls to the sentinel and waits for the page it loads.</summary>
    private static async Task Scroll(IRenderedComponent<RoomGalleryGrid> cut)
    {
        await cut.InvokeAsync(() => cut.Instance.OnSentinelIntersected()).WaitAsync(TimeSpan.FromSeconds(10));
        cut.WaitForAssertion(() => Assert.False(GetField<bool>(cut.Instance, "_isBatchLoading")));
        cut.Render();
    }

    private string FailedNote(int count) => L["GalleryLookupFailed", count].Value;

    private IEnumerable<AngleSharp.Dom.IElement> RetryButtons(IRenderedComponent<RoomGalleryGrid> cut) =>
        cut.FindAll("button").Where(b => WebUtility.HtmlDecode(b.TextContent).Trim() == L["Retry"].Value);

    /// <summary>Clicks Retry and waits for the whole load it starts, so later lookups would already be recorded.</summary>
    private async Task ClickRetry(IRenderedComponent<RoomGalleryGrid> cut)
    {
        await cut.InvokeAsync(() => RetryButtons(cut).Single().ClickAsync(new MouseEventArgs()))
            .WaitAsync(TimeSpan.FromSeconds(10));
        cut.WaitForAssertion(() => Assert.False(GetField<bool>(cut.Instance, "_isBatchLoading")));
        cut.Render();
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

    /// <summary>
    /// Issue #654: without a filter, the lookup of item 21 fails on page two. Retry looks up that item, and only that
    /// one (not item 22, whose lookup found no metadata), and keeps both pages.
    /// </summary>
    [Fact]
    public async Task Unfiltered_FailedLookupOnPageTwo_RetryLooksItUpInPlace()
    {
        Script(Mxc(21), Outcome.Fail, Outcome.Image);
        Script(Mxc(22), Outcome.NoMetadata);
        var cut = await RenderGrid(25);
        await Scroll(cut);
        Assert.Equal([Range(1, 20), Range(21, 25)], _batches);
        Assert.Equal(25, Cards(cut));
        Assert.Contains(FailedNote(1), Markup(cut));

        await ClickRetry(cut);

        Assert.Equal([Range(1, 20), Range(21, 25), [Mxc(21)]], _batches);
        Assert.Equal(25, Cards(cut));
        Assert.Equal([Needle], ShownImages(cut));
        Assert.DoesNotContain(FailedNote(1), Markup(cut));
        Assert.Empty(RetryButtons(cut));
    }

    /// <summary>
    /// Issue #654 under a type filter: item 26's lookup fails on page two, so the second page shows items 21 to 25 and
    /// 27 to 41. Retry looks up item 26 once more and shows it in its place, without collapsing to page one.
    /// </summary>
    [Fact]
    public async Task TypeFilter_FailedLookupOnPageTwo_RetryShowsItInPlace()
    {
        foreach (var id in Range(1, 50)) Script(id, Outcome.Photo);
        Script(Mxc(26), Outcome.Fail, Outcome.Photo);
        var cut = await RenderGrid(50);
        await InvokeHandler(cut, "OnTypeFilterChanged", "image");
        await Scroll(cut);
        Assert.Equal([.. Range(1, 25), .. Range(27, 41)], ShownImages(cut));
        Assert.Contains(FailedNote(1), Markup(cut));
        var before = _batches.Count;

        await ClickRetry(cut);

        Assert.Equal([[Mxc(26)]], _batches.Skip(before));
        Assert.Equal(Range(1, 41), ShownImages(cut));
        Assert.DoesNotContain(FailedNote(1), Markup(cut));

        // The rest still loads on the next scroll, without looking anything up again.
        await Scroll(cut);
        Assert.Equal(Range(1, 50), ShownImages(cut));
        Assert.Equal(before + 1, _batches.Count);
    }

    /// <summary>An item on page two that keeps failing stays shown and counted, and each Retry looks it up once.</summary>
    [Fact]
    public async Task Unfiltered_PersistentFailureOnPageTwo_StaysCountedAndRetryable()
    {
        Script(Mxc(21), Outcome.Fail);
        var cut = await RenderGrid(25);
        await Scroll(cut);

        await ClickRetry(cut);
        await ClickRetry(cut);

        Assert.Equal(3, LookupsOf(Mxc(21)));
        Assert.Equal(25, Cards(cut));
        Assert.Contains(FailedNote(1), Markup(cut));
        Assert.Single(RetryButtons(cut));
    }

    /// <summary>
    /// One Retry looks up at most 5 batches of 20 failed items, in room order; the rest stay counted for the next Retry.
    /// The gallery shows one page of the matches it found.
    /// </summary>
    [Fact]
    public async Task Retry_LooksUpAtMostFiveBatches_InRoomOrder()
    {
        foreach (var id in Range(21, 150)) Script(id, Outcome.Fail, Outcome.Photo);
        var cut = await RenderGrid(150);
        await InvokeHandler(cut, "OnTypeFilterChanged", "image");
        var checkMore = cut.FindAll("button").Single(b => WebUtility.HtmlDecode(b.TextContent).Trim() == L["GalleryCheckMore"].Value);
        await cut.InvokeAsync(() => checkMore.ClickAsync(new MouseEventArgs())).WaitAsync(TimeSpan.FromSeconds(10));
        cut.WaitForAssertion(() => Assert.False(GetField<bool>(cut.Instance, "_isBatchLoading")));
        cut.Render();
        Assert.Contains(FailedNote(130), Markup(cut));
        var before = _batches.Count;

        await ClickRetry(cut);

        Assert.Equal([Range(21, 40), Range(41, 60), Range(61, 80), Range(81, 100), Range(101, 120)], _batches.Skip(before));
        Assert.Equal(Range(21, 40), ShownImages(cut));
        Assert.Contains(FailedNote(30), Markup(cut));

        await ClickRetry(cut);

        Assert.Equal([Range(121, 140), Range(141, 150)], _batches.Skip(before + 5));
        Assert.DoesNotContain(FailedNote(30), Markup(cut));
        Assert.Empty(RetryButtons(cut));
    }

    /// <summary>
    /// A filter change while Retry waits for its lookup starts a new pass: the late failure doesn't count in it, and
    /// the old Retry changes nothing the new pass shows.
    /// </summary>
    [Fact]
    public async Task FilterChangeDuringRetry_DiscardsTheRetry()
    {
        Script(Mxc(21), Outcome.Fail, Outcome.Fail, Outcome.Text);
        var cut = await RenderGrid(25);
        await Scroll(cut);

        var gate = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        _gate = gate;
        var retry = cut.InvokeAsync(() => RetryButtons(cut).Single().ClickAsync(new MouseEventArgs()));
        await _gateReached.Task.WaitAsync(TimeSpan.FromSeconds(10));

        await InvokeHandler(cut, "OnTypeFilterChanged", "video");
        gate.SetResult();
        await retry.WaitAsync(TimeSpan.FromSeconds(10));
        cut.Render();

        Assert.Equal(3, LookupsOf(Mxc(21)));
        Assert.False(GetField<bool>(cut.Instance, "_isBatchLoading"));
        Assert.Contains(L["NoMediaFound"].Value, Markup(cut));
        Assert.DoesNotContain(FailedNote(1), Markup(cut));
        Assert.Empty(RetryButtons(cut));
    }

    /// <summary>Deleting an item whose lookup failed takes it out of the count, so Retry never looks it up.</summary>
    [Fact]
    public async Task DeletedFailedItem_IsNotCountedOrRetried()
    {
        Services.AddSingleton(Stub.Create<IMediaService>(s => s
            .On(nameof(IMediaService.DeleteMediaAsync), _ => Task.FromResult(OperationResult.Ok("deleted")))));
        Script(Mxc(21), Outcome.Fail);
        Script(Mxc(22), Outcome.Fail);
        var cut = await RenderGrid(25);
        await Scroll(cut);
        Assert.Contains(FailedNote(2), Markup(cut));

        var item = GetField<List<RoomMediaItemViewModel>>(cut.Instance, "_displayedMedia")!.Single(x => x.MediaId == Mxc(21));
        var delete = InvokeHandler(cut, "DeleteSingleMedia", item);
        cut.WaitForAssertion(() => Assert.Single(Confirmations));
        Confirmations[0].Result.SetResult(true);
        await delete.WaitAsync(TimeSpan.FromSeconds(10));
        cut.Render();
        Assert.Contains(FailedNote(1), Markup(cut));
        var before = _batches.Count;

        await ClickRetry(cut);

        Assert.Equal([[Mxc(22)]], _batches.Skip(before));
        Assert.Equal(24, Cards(cut));
    }
}
