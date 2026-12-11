using System.Net;
using AngleSharp.Dom;
using Bunit;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;
using MudBlazor;
using SynapseAdmin.Components.Pages;
using SynapseAdmin.Interfaces;
using SynapseAdmin.Models;
using SynapseAdmin.Models.ViewModels;
using SynapseAdmin.Resources;
using Xunit;

namespace SynapseAdmin.Tests.Components;

/// <summary>
/// The room directory page (#695): its rows, paging with the directory's <c>since</c> token, the search and the publish
/// dialog. Each load asks for 50 rooms; the stub answers by <c>since</c> token from <see cref="_pages"/>.
/// </summary>
public sealed class RoomDirectoryPageTests : DetailPageTestBase
{
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(10);

    // Synapse's since token is standard base64 and can hold '+', '/' and '=' (#580): the page passes it back unchanged.
    private const string SecondPage = "c2Vjb25k+/==";
    private const string ThirdPage = "dGhpcmQ=";

    private readonly Stub _rooms;
    private readonly Dictionary<string, Func<Task<OperationResult<PublicRoomDirectoryViewModel>>>> _pages = new()
    {
        [""] = () => Directory(SecondPage, Room("!first:hs", "First room")),
        [SecondPage] = () => Directory(ThirdPage, Room("!second:hs", "Second room")),
        [ThirdPage] = () => Directory(null, Room("!third:hs", "Third room"))
    };

    public RoomDirectoryPageTests()
    {
        Services.AddSingleton(Stub.Create<IRoomService>(out _rooms));
        _rooms.On(nameof(IRoomService.GetPublicRoomsAsync), args => _pages[(string?)args[1] ?? string.Empty]());
    }

    private IStringLocalizer<SharedResources> L => Services.GetRequiredService<IStringLocalizer<SharedResources>>();

    private static PublicRoomItemViewModel Room(string roomId, string? name) => new() { RoomId = roomId, Name = name };

    private static Task<OperationResult<PublicRoomDirectoryViewModel>> Directory(string? nextBatch, params PublicRoomItemViewModel[] rooms) =>
        Task.FromResult(OperationResult<PublicRoomDirectoryViewModel>.Ok(new PublicRoomDirectoryViewModel { Chunk = [.. rooms], NextBatch = nextBatch }));

    /// <summary>Each directory request: (limit, since, search term).</summary>
    private List<(int Limit, string? Since, string? Search)> Requests =>
        _rooms.CallsTo(nameof(IRoomService.GetPublicRoomsAsync)).Select(a => ((int)a[0]!, (string?)a[1], (string?)a[2])).ToList();

    private IElement Button(IRenderedComponent<RoomDirectory> cut, string key) =>
        cut.FindAll("button").Single(b => WebUtility.HtmlDecode(b.TextContent).Trim() == L[key].Value);

    private static Task Click(IRenderedComponent<RoomDirectory> cut, IElement button) =>
        cut.InvokeAsync(() => button.ClickAsync(new MouseEventArgs())).WaitAsync(Timeout);

    private static string RowText(IRenderedComponent<RoomDirectory> cut) =>
        WebUtility.HtmlDecode(Assert.Single(cut.FindAll("tbody tr")).TextContent);

    // ---- Rows ------------------------------------------------------------------------------------------------------

    /// <summary>A row shows the room's initial, name, topic, alias, ID and member count, and links to the room page.</summary>
    [Fact]
    public void Row_ShowsTheRoom_AndLinksToItsPageWithAnEscapedId()
    {
        _pages[""] = () => Directory(null, new PublicRoomItemViewModel
        {
            RoomId = "!abc/def:hs",
            Name = "lobby",
            Topic = "Say hello",
            CanonicalAlias = "#lobby:hs",
            NumJoinedMembers = 17
        });

        var cut = Render<RoomDirectory>();

        var cells = cut.FindAll("tbody tr td").Select(td => WebUtility.HtmlDecode(td.TextContent).Trim()).ToList();
        Assert.Equal("L", cells[0]);
        Assert.Contains("lobby", cells[1]);
        Assert.Contains("Say hello", cells[1]);
        Assert.Equal("#lobby:hs", cells[2]);
        Assert.Equal("!abc/def:hs", cells[3]);
        Assert.Equal("17", cells[4]);
        Assert.Equal("/rooms/%21abc%2Fdef%3Ahs", cut.Find("tbody a").GetAttribute("href"));
    }

    /// <summary>A room without a name or alias shows "No name", a chat icon instead of an initial, and a dash.</summary>
    [Fact]
    public void Row_WithoutNameOrAlias_ShowsPlaceholders()
    {
        _pages[""] = () => Directory(null, Room("!x:hs", null));

        var cut = Render<RoomDirectory>();

        var cells = cut.FindAll("tbody tr td").Select(td => WebUtility.HtmlDecode(td.TextContent).Trim()).ToList();
        Assert.Equal(string.Empty, cells[0]);
        Assert.NotNull(cut.Find("tbody tr td .mud-avatar svg"));
        Assert.Equal(L["NoName"].Value, cells[1]);
        Assert.Equal("-", cells[2]);
    }

    /// <summary>The estimated total shows under the table only when the server sends one.</summary>
    [Theory]
    [InlineData(1234, true)]
    [InlineData(null, false)]
    public void EstimatedTotal_ShowsOnlyWhenSent(int? estimate, bool shown)
    {
        _pages[""] = () => Task.FromResult(OperationResult<PublicRoomDirectoryViewModel>.Ok(
            new PublicRoomDirectoryViewModel { Chunk = [Room("!x:hs", "x")], TotalRoomCountEstimate = estimate }));

        var cut = Render<RoomDirectory>();

        // The label without its number, so that a line shown without an estimate counts as shown.
        var label = string.Format(L["EstimatedTotalRooms"], string.Empty).Trim();
        var markup = WebUtility.HtmlDecode(cut.Markup);
        Assert.Equal(shown, markup.Contains(label));
        Assert.Equal(shown, markup.Contains(string.Format(L["EstimatedTotalRooms"], 1234)));
    }

    /// <summary>An empty directory and a failed load both show the "no public rooms" alert and no pager.</summary>
    [Theory]
    [InlineData("empty")]
    [InlineData("failure")]
    public void EmptyOrFailedLoad_ShowsTheNoRoomsAlert(string kind)
    {
        _pages[""] = () => kind == "empty"
            ? Directory(SecondPage)
            : Task.FromResult(Make<OperationResult<PublicRoomDirectoryViewModel>>("failure"));

        var cut = Render<RoomDirectory>();

        Assert.Contains(L["NoPublicRoomsFound"].Value, WebUtility.HtmlDecode(cut.Find(".mud-alert").TextContent));
        Assert.Empty(cut.FindAll("table"));
        Assert.DoesNotContain(cut.FindAll("button"), b => b.TextContent.Trim() == L["Next"].Value);
    }

    // ---- Paging ----------------------------------------------------------------------------------------------------

    /// <summary>
    /// The first page asks without a token. Next passes the previous answer's <c>next_batch</c> back unchanged, and
    /// Previous returns to the token of the page before, down to none.
    /// </summary>
    [Fact]
    public async Task Paging_FollowsNextBatchForward_AndReturnsThroughTheVisitedTokens()
    {
        var cut = Render<RoomDirectory>();
        Assert.True(Button(cut, "Previous").HasAttribute("disabled"));

        await Click(cut, Button(cut, "Next"));
        Assert.Contains("Second room", RowText(cut));
        await Click(cut, Button(cut, "Next"));
        Assert.Contains("Third room", RowText(cut));
        Assert.True(Button(cut, "Next").HasAttribute("disabled"));

        await Click(cut, Button(cut, "Previous"));
        Assert.Contains("Second room", RowText(cut));
        await Click(cut, Button(cut, "Previous"));
        Assert.Contains("First room", RowText(cut));
        Assert.True(Button(cut, "Previous").HasAttribute("disabled"));

        Assert.Equal(
            [(50, null, null), (50, SecondPage, null), (50, ThirdPage, null), (50, SecondPage, null), (50, null, null)],
            Requests);
    }

    /// <summary>A search starts again from the first page, forgets the visited pages, and stays in the next requests.</summary>
    [Fact]
    public async Task Search_StartsFromTheFirstPage_AndKeepsTheTermWhilePaging()
    {
        var cut = Render<RoomDirectory>();
        await Click(cut, Button(cut, "Next"));

        await InvokeHandler(cut, "OnSearchChanged", "lob").WaitAsync(Timeout);
        Assert.True(Button(cut, "Previous").HasAttribute("disabled"));
        await Click(cut, Button(cut, "Next"));

        Assert.Equal([(50, null, null), (50, SecondPage, null), (50, null, "lob"), (50, SecondPage, "lob")], Requests);
    }

    /// <summary>Refresh reloads the page that is shown, with its token.</summary>
    [Fact]
    public async Task Refresh_ReloadsTheShownPage()
    {
        var cut = Render<RoomDirectory>();
        await Click(cut, Button(cut, "Next"));

        await Click(cut, Button(cut, "Refresh"));

        Assert.Equal([(50, null, null), (50, SecondPage, null), (50, SecondPage, null)], Requests);
        Assert.Contains("Second room", RowText(cut));
    }

    /// <summary>
    /// A load that a newer one replaced (a search typed while the previous one ran) can answer late. Its rooms or its
    /// failure must not replace what the newer load showed (the rule of #624).
    /// </summary>
    [Theory]
    [InlineData("success")]
    [InlineData("failure")]
    public async Task SupersededSearch_LateAnswer_ChangesNothing(string outcome)
    {
        var a = Pending<OperationResult<PublicRoomDirectoryViewModel>>();
        var cut = Render<RoomDirectory>();
        _rooms.On(nameof(IRoomService.GetPublicRoomsAsync), args => (string?)args[2] == "a"
            ? a.Task
            : Directory(null, Room("!b:hs", "Room B")));

        var searchA = InvokeHandler(cut, "OnSearchChanged", "a");
        await InvokeHandler(cut, "OnSearchChanged", "b").WaitAsync(Timeout);
        a.SetResult(outcome == "success"
            ? OperationResult<PublicRoomDirectoryViewModel>.Ok(new PublicRoomDirectoryViewModel { Chunk = [Room("!a:hs", "Room A")] })
            : Make<OperationResult<PublicRoomDirectoryViewModel>>("failure"));
        await searchA.WaitAsync(Timeout);

        Assert.Contains("Room B", RowText(cut));
        Assert.Empty(SnackbarStub.Calls);
        // The newer load also cancels the request it replaced (calls: first page, "a", "b").
        var tokens = _rooms.CallsTo(nameof(IRoomService.GetPublicRoomsAsync)).Select(args => (CancellationToken)args[3]!).ToList();
        Assert.Equal(3, tokens.Count);
        Assert.True(tokens[1].IsCancellationRequested);
        Assert.False(tokens[2].IsCancellationRequested);
    }

    // ---- Publish dialog --------------------------------------------------------------------------------------------

    /// <summary>
    /// Publishing a room reloads the directory from its first page and forgets the visited pages; a cancelled dialog
    /// reloads nothing.
    /// </summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task PublishDialog_ReloadsFromTheFirstPage_OnlyWhenARoomWasPublished(bool cancelled)
    {
        var dialog = Stub.Create<IDialogReference>(s => s.On("get_Result", _ => Task.FromResult<DialogResult?>(
            cancelled ? DialogResult.Cancel() : DialogResult.Ok(true))));
        DialogStub.On(nameof(IDialogService.ShowAsync), _ => Task.FromResult(dialog));
        var cut = Render<RoomDirectory>();
        await Click(cut, Button(cut, "Next"));

        await Click(cut, Button(cut, "PublishRoom"));

        var shown = Assert.Single(DialogStub.CallsTo(nameof(IDialogService.ShowAsync)));
        Assert.Equal(L["PublishRoomToDirectory"].Value, shown[0]);
        if (cancelled)
        {
            Assert.Equal([(50, null, null), (50, SecondPage, null)], Requests);
            Assert.Contains("Second room", RowText(cut));
        }
        else
        {
            Assert.Equal([(50, null, null), (50, SecondPage, null), (50, null, null)], Requests);
            Assert.Contains("First room", RowText(cut));
            Assert.True(Button(cut, "Previous").HasAttribute("disabled"));
        }
    }
}
