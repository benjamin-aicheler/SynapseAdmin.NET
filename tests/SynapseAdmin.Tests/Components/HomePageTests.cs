using System.Net;
using AngleSharp.Dom;
using Bunit;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;
using MudBlazor;
using SynapseAdmin.Components.Pages;
using SynapseAdmin.Extensions;
using SynapseAdmin.Gateways.Interfaces;
using SynapseAdmin.Interfaces;
using SynapseAdmin.Models;
using SynapseAdmin.Models.ViewModels;
using SynapseAdmin.Resources;
using Xunit;

namespace SynapseAdmin.Tests.Components;

/// <summary>
/// The dashboard (#695): the homeserver card, the three total cards, and the tables of latest reports, largest rooms
/// and top media users. Each read stands alone: one that a homeserver refuses (Tuwunel) or that fails leaves its card at
/// 0 or its table out, keeps the others, and shows no snackbar. <see cref="UserCreationDateTests"/> covers the latest
/// users.
/// </summary>
public sealed class HomePageTests : DetailPageTestBase
{
    private bool _supportsAdminApi = true;
    private string? _serverVersion = "1.165.0";
    private readonly Stub _users;
    private readonly Stub _rooms;
    private readonly Stub _reports;

    private OperationResult<(int, List<UserListViewModel>)> _userCount = OperationResult<(int, List<UserListViewModel>)>.Ok((42, []));
    private OperationResult<(int, List<RoomListViewModel>)> _roomCount = OperationResult<(int, List<RoomListViewModel>)>.Ok((17, []));
    private OperationResult<(int, List<EventReportListViewModel>)> _latestReports = OperationResult<(int, List<EventReportListViewModel>)>.Ok((
        5,
        [
            new EventReportListViewModel { Id = "1", UserId = "@bob/x:hs", Reason = "spam" },
            new EventReportListViewModel { Id = "2", UserId = "@carol:hs", Reason = " " }
        ]));
    private OperationResult<List<RoomStatisticsViewModel>> _largestRooms = OperationResult<List<RoomStatisticsViewModel>>.Ok(
    [
        new RoomStatisticsViewModel { RoomId = "!big/one:hs", Name = "Big room", EstimatedSize = 5_368_709_120 },
        new RoomStatisticsViewModel { RoomId = "!small:hs", Name = "Small room", EstimatedSize = 2048 }
    ]);
    private OperationResult<List<UserMediaStatisticsViewModel>> _topMediaUsers = OperationResult<List<UserMediaStatisticsViewModel>>.Ok(
    [
        new UserMediaStatisticsViewModel { UserId = "@dave/x:hs", DisplayName = "Dave", MediaCount = 12, TotalSize = 3_145_728 }
    ]);

    public HomePageTests()
    {
        var gateway = Stub.Create<IMatrixGateway>(s => s
            .On("get_SupportsAdminApi", _ => _supportsAdminApi)
            .On("get_ServerName", _ => "example.com")
            .On("get_HomeserverUrl", _ => "https://matrix.example.com")
            .On("get_ServerBrand", _ => "Synapse"));
        Services.AddSingleton(Stub.Create<IMatrixSessionService>(s => s
            .On("get_Gateway", _ => gateway)
            .On("get_IsLoggedIn", _ => true)
            .On(nameof(IMatrixSessionService.GetServerVersionAsync), _ => Task.FromResult(_serverVersion))));
        Services.AddSingleton(Stub.Create<IUserService>(out _users));
        _users
            .On(nameof(IUserService.GetUserListAsync), args => Task.FromResult((string)args[2]! == "name"
                ? _userCount
                : OperationResult<(int, List<UserListViewModel>)>.Ok((0, []))))
            .On(nameof(IUserService.GetTopMediaUsersAsync), _ => Task.FromResult(_topMediaUsers));
        Services.AddSingleton(Stub.Create<IRoomService>(out _rooms));
        _rooms
            .On(nameof(IRoomService.GetRoomListAsync), _ => Task.FromResult(_roomCount))
            .On(nameof(IRoomService.GetLargestRoomsAsync), _ => Task.FromResult(_largestRooms));
        Services.AddSingleton(Stub.Create<IEventReportService>(out _reports));
        _reports.On(nameof(IEventReportService.GetEventReportsAsync), _ => Task.FromResult(_latestReports));
    }

    private IStringLocalizer<SharedResources> L => Services.GetRequiredService<IStringLocalizer<SharedResources>>();

    private static string Text(IElement element) => WebUtility.HtmlDecode(element.TextContent).Trim();

    /// <summary>The totals in their card order: users, rooms, event reports.</summary>
    private static List<string> Totals(IRenderedComponent<Home> cut) => cut.FindAll(".mud-typography-h4").Select(Text).ToList();

    /// <summary>The table whose toolbar has the title <paramref name="key"/>, or <c>null</c>.</summary>
    private IElement? Table(IRenderedComponent<Home> cut, string key) =>
        cut.FindAll(".mud-table").SingleOrDefault(t => t.QuerySelector(".mud-toolbar h6") is { } title && Text(title) == L[key].Value);

    /// <summary>Each body row's cells, as text.</summary>
    private static List<List<string>> Rows(IElement table) =>
        table.QuerySelectorAll("tbody tr").Select(tr => tr.QuerySelectorAll("td").Select(Text).ToList()).ToList();

    private static List<string?> Links(IElement table) =>
        table.QuerySelectorAll("tbody a").Select(a => a.GetAttribute("href")).ToList();

    // ---- Homeserver card and totals --------------------------------------------------------------------------------

    /// <summary>The homeserver card names the server, its URL, and its brand and version.</summary>
    [Fact]
    public void HomeserverCard_ShowsServerNameUrlBrandAndVersion()
    {
        var cut = Render<Home>();

        var card = Text(cut.Find(".mud-card"));
        Assert.Contains("example.com", card);
        Assert.Contains("https://matrix.example.com", card);
        Assert.Contains("Synapse 1.165.0", card);
    }

    /// <summary>Without a version answer, the card leaves out the brand and version line.</summary>
    [Fact]
    public void HomeserverCard_WithoutVersion_LeavesOutTheVersionLine()
    {
        _serverVersion = null;

        var cut = Render<Home>();

        Assert.Empty(cut.FindAll(".mud-card .mud-typography-caption"));
    }

    /// <summary>The cards show the user, room and report totals, each from its own read.</summary>
    [Fact]
    public void Totals_ShowEachCount()
    {
        var cut = Render<Home>();

        Assert.Equal(["42", "17", "5"], Totals(cut));
        Assert.Equal((0, 1, "name"), Args(_rooms, nameof(IRoomService.GetRoomListAsync)));
        var reports = Assert.Single(_reports.CallsTo(nameof(IEventReportService.GetEventReportsAsync)));
        Assert.Equal((0, 5, SortDirection.Descending), ((int)reports[0]!, (int)reports[1]!, (SortDirection)reports[2]!));
        Assert.Equal(10, (int)Assert.Single(_users.CallsTo(nameof(IUserService.GetTopMediaUsersAsync)))[0]!);
        Assert.Empty(SnackbarStub.Calls);
    }

    private static (int, int, string) Args(Stub stub, string method)
    {
        var args = Assert.Single(stub.CallsTo(method));
        return ((int)args[0]!, (int)args[1]!, (string)args[2]!);
    }

    /// <summary>A gateway without the admin API shows only the homeserver card and reads nothing.</summary>
    [Fact]
    public void WithoutAdminApi_ShowsOnlyTheHomeserverCard()
    {
        _supportsAdminApi = false;

        var cut = Render<Home>();

        Assert.Empty(Totals(cut));
        Assert.Empty(cut.FindAll(".mud-table"));
        Assert.Empty(_users.Calls);
        Assert.Empty(_rooms.Calls);
        Assert.Empty(_reports.Calls);
    }

    // ---- Tables ----------------------------------------------------------------------------------------------------

    /// <summary>The latest reports link each reporter's page with an escaped ID, and show a dash for a blank reason.</summary>
    [Fact]
    public void LatestReports_LinkReportersAndShowADashForABlankReason()
    {
        var cut = Render<Home>();

        var table = Table(cut, "LatestEventReports")!;
        Assert.Equal([["@bob/x:hs", "spam"], ["@carol:hs", "-"]], Rows(table));
        Assert.Equal(["/users/%40bob%2Fx%3Ahs", "/users/%40carol%3Ahs"], Links(table));
    }

    /// <summary>The largest rooms show their name, ID and size through <c>FormatSize()</c>, and link the room page.</summary>
    [Fact]
    public void LargestRooms_ShowSizes_AndLinkEachRoom()
    {
        var cut = Render<Home>();

        var table = Table(cut, "LargestRooms")!;
        Assert.Equal(
            [
                ["Big room", "!big/one:hs", 5_368_709_120L.FormatSize(), L["Details"].Value],
                ["Small room", "!small:hs", 2048L.FormatSize(), L["Details"].Value]
            ],
            Rows(table));
        Assert.Equal(["/rooms/%21big%2Fone%3Ahs", "/rooms/%21small%3Ahs"], Links(table));
    }

    /// <summary>The top media users show name and ID, count and size through <c>FormatSize()</c>, and link the user page.</summary>
    [Fact]
    public void TopMediaUsers_ShowCountsAndSizes_AndLinkEachUser()
    {
        var cut = Render<Home>();

        var table = Table(cut, "TopMediaUsers")!;
        var row = Assert.Single(Rows(table));
        Assert.Contains("Dave", row[0]);
        Assert.Contains("@dave/x:hs", row[0]);
        Assert.Equal(["12", 3_145_728L.FormatSize(), L["Details"].Value], row[1..]);
        Assert.Equal(["/users/%40dave%2Fx%3Ahs"], Links(table));
    }

    /// <summary>An empty list leaves its table out.</summary>
    [Fact]
    public void EmptyStatistics_LeaveTheirTablesOut()
    {
        _largestRooms = OperationResult<List<RoomStatisticsViewModel>>.Ok([]);
        _topMediaUsers = OperationResult<List<UserMediaStatisticsViewModel>>.Ok(null!);

        var cut = Render<Home>();

        Assert.Null(Table(cut, "LargestRooms"));
        Assert.Null(Table(cut, "TopMediaUsers"));
        Assert.NotNull(Table(cut, "LatestEventReports"));
    }

    // ---- Refused and failed reads ----------------------------------------------------------------------------------

    public static TheoryData<string, Severity> FailedReads => new()
    {
        { "users", Severity.Warning }, { "users", Severity.Error },
        { "rooms", Severity.Warning }, { "rooms", Severity.Error },
        { "reports", Severity.Warning }, { "reports", Severity.Error },
        { "largest", Severity.Warning }, { "largest", Severity.Error },
        { "media", Severity.Warning }, { "media", Severity.Error }
    };

    /// <summary>
    /// A read that is refused (a warning, as Tuwunel's refusals are) or fails leaves only its own card at 0 or its own
    /// table out, and the page shows no snackbar.
    /// </summary>
    [Theory, MemberData(nameof(FailedReads))]
    public void FailedRead_LeavesOnlyItsOwnPart_WithoutASnackbar(string read, Severity severity)
    {
        var failure = new OperationResult { Success = false, Message = "No", Severity = severity };
        switch (read)
        {
            case "users": _userCount = WithData<(int, List<UserListViewModel>)>(failure); break;
            case "rooms": _roomCount = WithData<(int, List<RoomListViewModel>)>(failure); break;
            case "reports": _latestReports = WithData<(int, List<EventReportListViewModel>)>(failure); break;
            case "largest": _largestRooms = WithData<List<RoomStatisticsViewModel>>(failure); break;
            case "media": _topMediaUsers = WithData<List<UserMediaStatisticsViewModel>>(failure); break;
        }

        var cut = Render<Home>();

        Assert.Equal(
            [read == "users" ? "0" : "42", read == "rooms" ? "0" : "17", read == "reports" ? "0" : "5"],
            Totals(cut));
        Assert.Equal(read == "reports" ? 0 : 2, Rows(Table(cut, "LatestEventReports")!).Count(r => r.Count > 1));
        Assert.Equal(read != "largest", Table(cut, "LargestRooms") is not null);
        Assert.Equal(read != "media", Table(cut, "TopMediaUsers") is not null);
        Assert.Empty(SnackbarStub.Calls);
    }
}
