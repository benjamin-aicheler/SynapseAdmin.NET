using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;
using SynapseAdmin.Components.Pages;
using SynapseAdmin.Interfaces;
using SynapseAdmin.Models;
using SynapseAdmin.Models.ViewModels;
using SynapseAdmin.Resources;
using Xunit;

namespace SynapseAdmin.Tests.Components;

/// <summary>
/// Issue #624: a list page's table load that a newer one replaced (a new search or filter) can still answer late.
/// MudTable cancels its token and drops its rows, and the page must drop the rest: the count above the table and any
/// failure snackbar. Each test starts load A for filter "a" and holds its answer, lets load B for filter "b" answer
/// with one row, then releases A with nine rows' worth of total, or a failure.
/// </summary>
public class SupersededListLoadTests : DetailPageTestBase
{
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(10);

    private readonly Queue<Task<OperationResult<(int, List<RoomListViewModel>)>>> _rooms = new();
    private readonly Queue<Task<OperationResult<(int, List<UserListViewModel>)>>> _users = new();
    private readonly Queue<Task<OperationResult<(int, List<EventReportListViewModel>)>>> _reports = new();
    private readonly Queue<Task<OperationResult<List<FederationDestinationListViewModel>>>> _destinations = new();

    public SupersededListLoadTests()
    {
        Services.AddSingleton(Stub.Create<IRoomService>(s => s.On(nameof(IRoomService.GetRoomListAsync), _ => _rooms.Dequeue())));
        Services.AddSingleton(Stub.Create<IUserService>(s => s.On(nameof(IUserService.GetUserListAsync), _ => _users.Dequeue())));
        Services.AddSingleton(Stub.Create<IEventReportService>(s => s.On(nameof(IEventReportService.GetEventReportsAsync), _ => _reports.Dequeue())));
        Services.AddSingleton(Stub.Create<IFederationService>(s => s.On(nameof(IFederationService.GetAllDestinationsAsync), _ => _destinations.Dequeue())));
    }

    private IStringLocalizer<SharedResources> L => Services.GetRequiredService<IStringLocalizer<SharedResources>>();

    private static Task<OperationResult<(int, List<T>)>> Page<T>(int total, T row) =>
        Task.FromResult(OperationResult<(int, List<T>)>.Ok((total, [row])));

    /// <summary>Releases load A with a total of 9 and its own row, or with a failure.</summary>
    private static void Release<T>(TaskCompletionSource<OperationResult<(int, List<T>)>> a, string outcome, T row) =>
        a.SetResult(outcome == "success"
            ? OperationResult<(int, List<T>)>.Ok((9, [row]))
            : WithData<(int, List<T>)>(Make<OperationResult>("failure")));

    /// <summary>
    /// Starts load A with <paramref name="handler"/>("a"), then load B with ("b") and waits for it, then releases A and
    /// waits for A's handler, which returns only after the table has processed A's answer.
    /// </summary>
    private static async Task SupersedeThenRelease<TPage>(IRenderedComponent<TPage> cut, string handler, Action releaseA)
        where TPage : IComponent
    {
        var a = InvokeHandler(cut, handler, "a");
        await InvokeHandler(cut, handler, "b").WaitAsync(Timeout);
        releaseA();
        await a.WaitAsync(Timeout);
    }

    /// <summary>The table shows only B's row, the count above it is B's, and no snackbar was shown.</summary>
    private void AssertShowsLoadB<TPage>(IRenderedComponent<TPage> cut, string countKey, string rowB, string rowA)
        where TPage : IComponent
    {
        var row = Assert.Single(cut.FindAll("tbody tr"));
        Assert.Contains(rowB, row.TextContent);
        Assert.DoesNotContain(rowA, row.TextContent);

        var markup = System.Net.WebUtility.HtmlDecode(cut.Markup);
        Assert.Contains(string.Format(L[countKey], 1), markup);
        Assert.DoesNotContain(string.Format(L[countKey], 9), markup);
        Assert.DoesNotContain(string.Format(L[countKey], 0), markup);
    }

    [Theory]
    [InlineData("success")]
    [InlineData("failure")]
    public async Task Rooms_LateAnswerOfAReplacedLoad_ChangesNothing(string outcome)
    {
        var a = Pending<OperationResult<(int, List<RoomListViewModel>)>>();
        _rooms.Enqueue(Page(5, new RoomListViewModel { RoomId = "!initial:hs" }));
        _rooms.Enqueue(a.Task);
        _rooms.Enqueue(Page(1, new RoomListViewModel { RoomId = "!b:hs" }));
        var cut = Render<Rooms>();
        cut.WaitForAssertion(() => Assert.Contains("!initial:hs", cut.Markup));

        await SupersedeThenRelease(cut, "OnSearchChanged", () => Release(a, outcome, new RoomListViewModel { RoomId = "!a:hs" }));

        AssertShowsLoadB(cut, "MatchingRoomsCount", "!b:hs", "!a:hs");
        AssertSnackbars();
    }

    [Theory]
    [InlineData("success")]
    [InlineData("failure")]
    public async Task Users_LateAnswerOfAReplacedLoad_ChangesNothing(string outcome)
    {
        var a = Pending<OperationResult<(int, List<UserListViewModel>)>>();
        _users.Enqueue(Page(5, new UserListViewModel { UserId = "@initial:hs" }));
        _users.Enqueue(a.Task);
        _users.Enqueue(Page(1, new UserListViewModel { UserId = "@b:hs" }));
        var cut = Render<Users>();
        cut.WaitForAssertion(() => Assert.Contains("@initial:hs", cut.Markup));

        await SupersedeThenRelease(cut, "OnSearchChanged", () => Release(a, outcome, new UserListViewModel { UserId = "@a:hs" }));

        AssertShowsLoadB(cut, "MatchingUsersCount", "@b:hs", "@a:hs");
        AssertSnackbars();
    }

    [Theory]
    [InlineData("success")]
    [InlineData("failure")]
    public async Task EventReports_LateAnswerOfAReplacedLoad_ChangesNothing(string outcome)
    {
        var a = Pending<OperationResult<(int, List<EventReportListViewModel>)>>();
        _reports.Enqueue(Page(5, new EventReportListViewModel { Id = "initial-report", RoomId = "!r:hs" }));
        _reports.Enqueue(a.Task);
        _reports.Enqueue(Page(1, new EventReportListViewModel { Id = "report-b", RoomId = "!r:hs" }));
        var cut = Render<EventReports>();
        cut.WaitForAssertion(() => Assert.Contains("initial-report", cut.Markup));

        await SupersedeThenRelease(cut, "OnRoomIdChanged", () => Release(a, outcome, new EventReportListViewModel { Id = "report-a", RoomId = "!r:hs" }));

        AssertShowsLoadB(cut, "MatchingEventReportsCount", "report-b", "report-a");
        AssertSnackbars();
    }

    /// <summary>
    /// The federation page loads the whole list once and filters it locally, so only loads before the first complete
    /// one can overlap: the first load fails here, and A and B both load the list again.
    /// </summary>
    [Theory]
    [InlineData("success")]
    [InlineData("failure")]
    public async Task Federation_LateAnswerOfAReplacedLoad_ChangesNothing(string outcome)
    {
        var initialFailure = Make<OperationResult<List<FederationDestinationListViewModel>>>("failure");
        var a = Pending<OperationResult<List<FederationDestinationListViewModel>>>();
        _destinations.Enqueue(Task.FromResult(initialFailure));
        _destinations.Enqueue(a.Task);
        _destinations.Enqueue(Task.FromResult(OperationResult<List<FederationDestinationListViewModel>>.Ok(
            [new FederationDestinationListViewModel { Destination = "b.org" }, new FederationDestinationListViewModel { Destination = "c.org" }])));
        var cut = Render<FederationDestinations>();
        cut.WaitForAssertion(() => AssertSnackbars(initialFailure));

        // A's list has nine destinations that match "b".
        await SupersedeThenRelease(cut, "OnSearchChanged", () => a.SetResult(outcome == "success"
            ? OperationResult<List<FederationDestinationListViewModel>>.Ok(
                Enumerable.Range(1, 9).Select(i => new FederationDestinationListViewModel { Destination = $"b{i}.a.org" }).ToList())
            : Make<OperationResult<List<FederationDestinationListViewModel>>>("failure")));

        AssertShowsLoadB(cut, "MatchingDestinationsCount", "b.org", "a.org");
        AssertSnackbars(initialFailure);
    }
}
