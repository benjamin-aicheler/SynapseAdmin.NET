using Bunit;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Logging;
using MudBlazor;
using SynapseAdmin.Components.Pages;
using SynapseAdmin.Interfaces;
using SynapseAdmin.Models;
using SynapseAdmin.Gateways.Models.Responses;
using SynapseAdmin.Models.ViewModels;
using SynapseAdmin.Resources;
using SynapseAdmin.Tests.TestSupport;
using Xunit;

namespace SynapseAdmin.Tests.Components;

/// <summary>
/// Issue #367: destructive room actions must target the room shown in the UI,
/// never a newer route parameter, and stale room data must never be shown.
/// </summary>
public class RoomDetailsStaleSelectionTests : DetailPageTestBase
{
    private const string RoomA = "!a:hs";
    private const string RoomB = "!b:hs";

    private readonly Stub _rooms;
    private readonly Dictionary<string, TaskCompletionSource<OperationResult<RoomDetailViewModel>>> _pendingDetails = new();
    private readonly Dictionary<string, CancellationToken> _detailTokens = new();
    private TaskCompletionSource<OperationResult<List<RoomMediaItemViewModel>>>? _pendingMediaBatch;

    public RoomDetailsStaleSelectionTests()
    {
        Services.AddSingleton(Stub.Create<IRoomService>(out _rooms));
        _rooms
            .On(nameof(IRoomService.GetRoomDetailsAsync), args =>
            {
                var roomId = (string)args[0]!;
                _detailTokens[roomId] = (CancellationToken)args[1]!;
                if (_pendingDetails.TryGetValue(roomId, out var pending)) return pending.Task;
                return Task.FromResult(Found(roomId));
            })
            .On(nameof(IRoomService.GetRoomMessagesAsync), _ =>
                Task.FromResult(OperationResult<RoomMessagesViewModel>.Ok(new RoomMessagesViewModel())))
            .On(nameof(IRoomService.GetMediaMetadataBatchAsync), args =>
                _pendingMediaBatch?.Task ?? Task.FromResult(OperationResult<List<RoomMediaItemViewModel>>.Ok(
                    ((List<string>)args[0]!).Select(m => new RoomMediaItemViewModel { MediaId = m }).ToList())))
            .On(nameof(IRoomService.DeleteRoomAsync), _ => Task.FromResult(OperationResult<string>.Ok(string.Empty)))
            .On(nameof(IRoomService.QuarantineMediaAsync), _ => Task.FromResult(OperationResult.Ok()))
            .On(nameof(IRoomService.BlockRoomAsync), _ => Task.FromResult(OperationResult.Ok()));
    }

    private static OperationResult<RoomDetailViewModel> Found(string roomId) =>
        OperationResult<RoomDetailViewModel>.Ok(new RoomDetailViewModel
        {
            RoomId = roomId,
            Name = roomId == RoomA ? "Alpha Lounge" : "Bravo Lounge",
            Media = new RoomMediaViewModel
            {
                Local = [new RoomMediaItemViewModel { MediaId = $"mxc://hs/local-{roomId[1]}" }],
                Remote = [new RoomMediaItemViewModel { MediaId = $"mxc://remote/remote-{roomId[1]}" }]
            }
        });

    private static OperationResult<RoomDetailViewModel> Failed() =>
        OperationResult<RoomDetailViewModel>.Failure("Room could not be loaded");

    private IRenderedComponent<RoomDetails> RenderRoom(string roomId) =>
        Render<RoomDetails>(p => p.Add(x => x.RoomId, roomId));

    private static void Navigate(IRenderedComponent<RoomDetails> cut, string roomId) =>
        cut.Render(p => p.Add(x => x.RoomId, roomId));

    private IReadOnlyList<object?[]> DeleteCalls => _rooms.CallsTo(nameof(IRoomService.DeleteRoomAsync));

    [Fact]
    public async Task FailedLoadAfterNavigation_DoesNotShowPreviousRoomOrAllowActions()
    {
        var cut = RenderRoom(RoomA);
        cut.WaitForAssertion(() => Assert.Contains("Alpha Lounge", cut.Markup));

        _pendingDetails[RoomB] = Pending<OperationResult<RoomDetailViewModel>>();
        Navigate(cut, RoomB);

        // While B is loading, A must already be gone.
        cut.WaitForAssertion(() => Assert.DoesNotContain("Alpha Lounge", cut.Markup));

        _pendingDetails[RoomB].SetResult(Failed());
        cut.WaitForAssertion(() => Assert.Contains("Room could not be loaded", cut.Markup));
        Assert.DoesNotContain("Alpha Lounge", cut.Markup);
        Assert.Null(GetField<RoomDetailViewModel>(cut.Instance, "room"));

        // Even if a handler is triggered, nothing is deleted and no confirmation is shown.
        await InvokeHandler(cut, "DeleteRoom");
        await InvokeHandler(cut, "DeleteAndBlockRoom");
        await InvokeHandler(cut, "QuarantineMedia");
        await InvokeHandler(cut, "BlockRoom");
        await InvokeHandler(cut, "UnblockRoom");
        Assert.Empty(Confirmations);
        Assert.Empty(DeleteCalls);
        Assert.Empty(_rooms.CallsTo(nameof(IRoomService.QuarantineMediaAsync)));
        Assert.Empty(_rooms.CallsTo(nameof(IRoomService.BlockRoomAsync)));
    }

    [Fact]
    public async Task ReversedResponseOrder_OlderResponseDoesNotOverwriteNewerRoom()
    {
        _pendingDetails[RoomA] = Pending<OperationResult<RoomDetailViewModel>>();
        _pendingDetails[RoomB] = Pending<OperationResult<RoomDetailViewModel>>();

        var cut = RenderRoom(RoomA);
        Navigate(cut, RoomB);

        // The request for A is cancelled as soon as B is selected.
        cut.WaitForAssertion(() => Assert.True(_detailTokens.ContainsKey(RoomB)));
        Assert.True(_detailTokens[RoomA].IsCancellationRequested);
        Assert.False(_detailTokens[RoomB].IsCancellationRequested);

        _pendingDetails[RoomB].SetResult(Found(RoomB));
        cut.WaitForAssertion(() => Assert.Contains("Bravo Lounge", cut.Markup));

        // A's response arrives late (server ignored cancellation) and must be discarded.
        _pendingDetails[RoomA].SetResult(Found(RoomA));
        cut.WaitForAssertion(() => Assert.Contains("Bravo Lounge", cut.Markup));
        Assert.DoesNotContain("Alpha Lounge", cut.Markup);
        Assert.Equal(RoomB, GetField<RoomDetailViewModel>(cut.Instance, "room")!.RoomId);

        var action = InvokeHandler(cut, "DeleteRoom");
        cut.WaitForAssertion(() => Assert.Single(Confirmations));
        Assert.Contains(RoomB, Confirmations[0].Message);
        Confirmations[0].Result.SetResult(true);
        await action;

        Assert.Equal(RoomB, Assert.Single(DeleteCalls)[0]);
    }

    [Theory]
    [InlineData("DeleteRoom")]
    [InlineData("DeleteAndBlockRoom")]
    [InlineData("QuarantineMedia")]
    [InlineData("BlockRoom")]
    [InlineData("UnblockRoom")]
    public async Task NavigationDuringConfirmation_AbortsActionInsteadOfRetargeting(string handler)
    {
        var cut = RenderRoom(RoomA);
        cut.WaitForAssertion(() => Assert.Contains("Alpha Lounge", cut.Markup));

        var action = InvokeHandler(cut, handler);
        cut.WaitForAssertion(() => Assert.Single(Confirmations));
        Assert.Contains("Alpha Lounge", Confirmations[0].Message);
        Assert.Contains(RoomA, Confirmations[0].Message);

        Navigate(cut, RoomB);
        cut.WaitForAssertion(() => Assert.Contains("Bravo Lounge", cut.Markup));

        Confirmations[0].Result.SetResult(true);
        await action;

        Assert.Empty(DeleteCalls);
        Assert.Empty(_rooms.CallsTo(nameof(IRoomService.QuarantineMediaAsync)));
        Assert.Empty(_rooms.CallsTo(nameof(IRoomService.BlockRoomAsync)));
        Assert.True(WarningShown());
    }

    [Theory]
    [InlineData("DeleteRoom", false)]
    [InlineData("DeleteAndBlockRoom", true)]
    public async Task ConfirmedDelete_TargetsDisplayedRoom(string handler, bool expectedBlock)
    {
        var cut = RenderRoom(RoomA);
        cut.WaitForAssertion(() => Assert.Contains("Alpha Lounge", cut.Markup));

        var action = InvokeHandler(cut, handler);
        cut.WaitForAssertion(() => Assert.Single(Confirmations));
        Confirmations[0].Result.SetResult(true);
        await action;

        var call = Assert.Single(DeleteCalls);
        Assert.Equal(RoomA, call[0]);
        Assert.Equal(expectedBlock, call[1]);
        Assert.Equal(true, call[2]);
        Assert.False(WarningShown());
    }

    private static Task<TableData<RoomMediaItemViewModel>> InvokeMediaLoader(
        IRenderedComponent<RoomDetails> cut, string name, CancellationToken token = default)
    {
        var method = typeof(RoomDetails).GetMethod(name, System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!;
        var state = new TableState { Page = 0, PageSize = 10 };
        return cut.InvokeAsync(() => (Task<TableData<RoomMediaItemViewModel>>)method.Invoke(cut.Instance, [state, token])!);
    }

    public static TheoryData<string, bool, bool> PendingMediaCases => new()
    {
        // loader, B fails to load (vs. still loading), batch result is a failure (vs. success)
        { "LoadLocalMedia", false, false },
        { "LoadLocalMedia", true, false },
        { "LoadLocalMedia", true, true },
        { "LoadRemoteMedia", false, false },
        { "LoadRemoteMedia", true, false },
        { "LoadRemoteMedia", true, true },
    };

    [Theory]
    [MemberData(nameof(PendingMediaCases))]
    public async Task PendingMediaRequestDuringNavigation_IsDiscardedWithoutThrowing(string loader, bool roomBFails, bool batchFails)
    {
        var cut = RenderRoom(RoomA);
        cut.WaitForAssertion(() => Assert.Contains("Alpha Lounge", cut.Markup));

        _pendingMediaBatch = Pending<OperationResult<List<RoomMediaItemViewModel>>>();
        var mediaLoad = InvokeMediaLoader(cut, loader);

        _pendingDetails[RoomB] = Pending<OperationResult<RoomDetailViewModel>>();
        Navigate(cut, RoomB);
        cut.WaitForAssertion(() => Assert.DoesNotContain("Alpha Lounge", cut.Markup));
        if (roomBFails)
        {
            _pendingDetails[RoomB].SetResult(Failed());
            cut.WaitForAssertion(() => Assert.Contains("Room could not be loaded", cut.Markup));
        }
        var snackbarCallsBefore = SnackbarStub.CallsTo(nameof(ISnackbar.Add)).Count;

        // A's media response arrives after `room` was cleared; it must be discarded, not dereference the null model.
        _pendingMediaBatch.SetResult(batchFails
            ? OperationResult<List<RoomMediaItemViewModel>>.Failure("media failed")
            : OperationResult<List<RoomMediaItemViewModel>>.Ok([new RoomMediaItemViewModel { MediaId = "mxc://hs/local-a" }]));
        var data = await mediaLoad;

        Assert.Empty(data.Items!);
        Assert.Equal(0, data.TotalItems);
        Assert.Equal(snackbarCallsBefore, SnackbarStub.CallsTo(nameof(ISnackbar.Add)).Count);
    }

    [Theory]
    [InlineData("LoadLocalMedia", "mxc://hs/local-a")]
    [InlineData("LoadRemoteMedia", "mxc://remote/remote-a")]
    public async Task MediaLoader_ReturnsDisplayedRoomMedia(string loader, string expectedMediaId)
    {
        var cut = RenderRoom(RoomA);
        cut.WaitForAssertion(() => Assert.Contains("Alpha Lounge", cut.Markup));

        var data = await InvokeMediaLoader(cut, loader);

        Assert.Equal(1, data.TotalItems);
        Assert.Equal(expectedMediaId, Assert.Single(data.Items!).MediaId);
    }

    // ---- Purge status polling --------------------------------------------------------------------

    private IStringLocalizer<SharedResources> Localizer => Services.GetRequiredService<IStringLocalizer<SharedResources>>();

    private IReadOnlyList<object?[]> StatusCalls => _rooms.CallsTo(nameof(IRoomService.GetPurgeHistoryStatusAsync));
    private IReadOnlyList<object?[]> ClearCalls => _rooms.CallsTo(nameof(IRoomService.ClearActivePurgeId));

    /// <summary>
    /// Released once for each status check of <see cref="RenderPurgingRoom"/>; see <see cref="NextStatusCheckAsync"/>. The
    /// poller checks on a thread-pool thread, and a pending answer renders nothing, so <c>WaitForAssertion</c> could miss a
    /// check made after the last render (#651).
    /// </summary>
    private readonly SemaphoreSlim _statusChecked = new(0);

    /// <summary>Waits for the page's next purge status check.</summary>
    private async Task NextStatusCheckAsync() =>
        Assert.True(await _statusChecked.WaitAsync(TimeSpan.FromSeconds(10)), "The page didn't check the purge's status.");
    private IReadOnlyList<object?[]> SnackbarCalls => SnackbarStub.CallsTo(nameof(ISnackbar.Add));

    private static OperationResult<SynapseAdminPurgeHistoryStatusResponse> PurgeStatus(string status, string? error = null) =>
        OperationResult<SynapseAdminPurgeHistoryStatusResponse>.Ok(new SynapseAdminPurgeHistoryStatusResponse { Status = status, Error = error });

    /// <summary>Room A has a tracked purge; polling starts once the room is loaded and asks <paramref name="status"/>.</summary>
    private IRenderedComponent<RoomDetails> RenderPurgingRoom(Func<Task<OperationResult<SynapseAdminPurgeHistoryStatusResponse>>> status)
    {
        _rooms
            .On(nameof(IRoomService.GetActivePurgeId), args => (string)args[0]! == RoomA ? "purge-a" : null)
            .On(nameof(IRoomService.GetPurgeHistoryStatusAsync), _ =>
            {
                var answer = status();
                _statusChecked.Release();
                return answer;
            });
        var cut = RenderRoom(RoomA);
        cut.WaitForAssertion(() => Assert.Contains("Alpha Lounge", cut.Markup));
        return cut;
    }

    private void AssertPurgeClearedAndReported(IRenderedComponent<RoomDetails> cut, string message, Severity severity)
    {
        cut.WaitForAssertion(() => Assert.NotEmpty(SnackbarCalls));
        cut.WaitForAssertion(() => Assert.DoesNotContain(Localizer["PurgeInProgress"].Value, cut.Markup));
        Assert.Equal([RoomA, "purge-a"], Assert.Single(ClearCalls));
        var snackbar = Assert.Single(SnackbarCalls);
        Assert.Equal(message, snackbar[0]);
        Assert.Equal(severity, snackbar[1]);
    }

    [Fact]
    public void CompletePurgeStatus_ClearsThePurge_AndReportsSuccess()
    {
        var cut = RenderPurgingRoom(() => Task.FromResult(PurgeStatus("complete")));

        AssertPurgeClearedAndReported(cut, Localizer["PurgeCompleted"].Value, Severity.Success);
        Assert.Equal("purge-a", Assert.Single(StatusCalls)[0]);
    }

    /// <summary>
    /// A failed purge is reported with a localized message only. The homeserver's error text goes to the log
    /// (<c>RoomService</c>), as for a failed room deletion (#518).
    /// </summary>
    [Theory]
    [InlineData("disk full")]
    [InlineData(null)]
    [InlineData("")]
    public void FailedPurgeStatus_ClearsThePurge_AndReportsALocalizedFailure(string? error)
    {
        var cut = RenderPurgingRoom(() => Task.FromResult(PurgeStatus("failed", error)));

        AssertPurgeClearedAndReported(cut, Localizer["PurgeFailed"].Value, Severity.Error);
        Assert.DoesNotContain("disk full", cut.Markup);
    }

    [Fact]
    public void ActivePurgeStatus_KeepsThePurge_AndShowsItAsRunning()
    {
        var cut = RenderPurgingRoom(() => Task.FromResult(PurgeStatus("active")));

        cut.WaitForAssertion(() => Assert.Single(cut.FindAll(".mud-alert .mud-progress-circular")));
        var chip = Assert.Single(cut.FindAll(".mud-alert .mud-chip"));
        Assert.Equal(Localizer["PurgeStatusActive"].Value, chip.TextContent.Trim());
        Assert.Empty(ClearCalls);
        Assert.Empty(SnackbarCalls);
    }

    [Fact]
    public void ThrowingStatusRequest_ClearsThePurge_AndReportsTheError()
    {
        var cut = RenderPurgingRoom(() =>
            Task.FromException<OperationResult<SynapseAdminPurgeHistoryStatusResponse>>(new InvalidOperationException("boom")));

        AssertPurgeClearedAndReported(cut, Localizer["ErrorFetchingPurgeStatus"].Value, Severity.Error);
    }

    /// <summary>
    /// If the error cleanup after a failed status request fails too, for example because the circuit is gone, the
    /// polling error is still logged and the cleanup failure doesn't escape. Since O-01 the cleanup failure is logged
    /// at Debug.
    /// </summary>
    [Fact]
    public async Task FailingCleanupAfterAPollingError_LogsThePollingError_AndTheCleanupFailureAtDebug()
    {
        var logger = new RecordingLogger<RoomDetails>();
        Services.AddSingleton<ILogger<RoomDetails>>(logger);
        var snackbarTried = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var cleanupFailure = new InvalidOperationException("circuit gone");
        SnackbarStub.On(nameof(ISnackbar.Add), _ =>
        {
            snackbarTried.TrySetResult();
            throw cleanupFailure;
        });
        var pollingError = new InvalidOperationException("boom");

        RenderPurgingRoom(() => Task.FromException<OperationResult<SynapseAdminPurgeHistoryStatusResponse>>(pollingError));

        await snackbarTried.Task.WaitAsync(TimeSpan.FromSeconds(10));
        Assert.Equal([RoomA, "purge-a"], Assert.Single(ClearCalls));
        var error = Assert.Single(logger.Entries, e => e.Level == LogLevel.Error);
        Assert.Equal("Unexpected error in purge polling loop for room {RoomId}, purge ID {PurgeId}", error.Template);
        Assert.Same(pollingError, error.Exception);

        // The cleanup failure is logged after the snackbar call throws; polling runs in the background.
        const string CleanupTemplate = "Purge polling cleanup failed for room {RoomId} (circuit likely gone)";
        Assert.True(SpinWait.SpinUntil(() => logger.Entries.Any(e => e.Template == CleanupTemplate), TimeSpan.FromSeconds(10)));
        var cleanup = Assert.Single(logger.Entries, e => e.Template == CleanupTemplate);
        Assert.Equal(LogLevel.Debug, cleanup.Level);
        Assert.Equal(new Dictionary<string, object?> { ["RoomId"] = RoomA }, cleanup.Arguments);
        Assert.Same(cleanupFailure, cleanup.Exception);
    }

    /// <summary>Navigating away stops polling: a late "complete" for room A's purge changes nothing.</summary>
    [Fact]
    public async Task NavigationDuringStatusRequest_IgnoresTheLateStatus()
    {
        var requested = Pending<bool>();
        var pending = Pending<OperationResult<SynapseAdminPurgeHistoryStatusResponse>>();
        var cut = RenderPurgingRoom(() =>
        {
            requested.TrySetResult(true);
            return pending.Task;
        });
        await requested.Task.WaitAsync(TimeSpan.FromSeconds(10));
        Assert.Contains(Localizer["PurgeInProgress"].Value, cut.Markup);

        Navigate(cut, RoomB);
        cut.WaitForAssertion(() => Assert.Contains("Bravo Lounge", cut.Markup));
        pending.SetResult(PurgeStatus("complete"));
        await Task.Delay(500);

        Assert.Empty(ClearCalls);
        Assert.Empty(SnackbarCalls);
        Assert.Single(StatusCalls);
    }

    /// <summary>
    /// A status request that answers "cancelled" after the page moved on is not a failed attempt: nothing is logged,
    /// cleared or reported (#535 characterization).
    /// </summary>
    [Fact]
    public async Task CancelledStatusAfterNavigation_LogsClearsAndReportsNothing()
    {
        var logger = new RecordingLogger<RoomDetails>();
        Services.AddSingleton<ILogger<RoomDetails>>(logger);
        var pending = Pending<OperationResult<SynapseAdminPurgeHistoryStatusResponse>>();
        var cut = RenderPurgingRoom(() => pending.Task);
        await NextStatusCheckAsync();
        Assert.Single(StatusCalls);

        Navigate(cut, RoomB);
        cut.WaitForAssertion(() => Assert.Contains("Bravo Lounge", cut.Markup));
        pending.SetResult(OperationResult<SynapseAdminPurgeHistoryStatusResponse>.Cancelled());
        await Task.Delay(500);

        Assert.DoesNotContain(logger.Entries, e => e.Level >= LogLevel.Warning);
        Assert.Empty(ClearCalls);
        Assert.Empty(SnackbarCalls);
        Assert.Single(StatusCalls);
    }

    /// <summary>
    /// Failed status requests are retried every 5 s; the fifth failure in a row clears the purge and reports it. Each
    /// failure logs a warning with its attempt number and the limit (#427). Takes about 20 s, because the poll interval
    /// is a constant.
    /// </summary>
    [Fact]
    public void FiveFailedStatusRequestsInARow_AreLogged_ThenClearThePurgeAndReportTheError()
    {
        var logger = new RecordingLogger<RoomDetails>();
        Services.AddSingleton<ILogger<RoomDetails>>(logger);
        (int Clears, int Snackbars)? beforeFifthRequest = null;
        var cut = RenderPurgingRoom(() =>
        {
            if (StatusCalls.Count == 5) beforeFifthRequest = (ClearCalls.Count, SnackbarCalls.Count);
            return Task.FromResult(OperationResult<SynapseAdminPurgeHistoryStatusResponse>.Failure("status unavailable"));
        });

        cut.WaitForAssertion(() => Assert.Single(ClearCalls), TimeSpan.FromSeconds(30));
        Assert.Equal((0, 0), beforeFifthRequest);
        Assert.Equal(5, StatusCalls.Count);
        AssertPurgeClearedAndReported(cut, Localizer["ErrorFetchingPurgeStatus"].Value, Severity.Error);

        var warnings = logger.Entries.Where(e => e.Level == LogLevel.Warning).ToList();
        Assert.All(warnings, w => Assert.Equal(
            "Failed to get purge status for room {RoomId}, purge ID {PurgeId}. Attempt {Attempt} of {MaxAttempts}. Error: {Error}",
            w.Template));
        Assert.Equal([1, 2, 3, 4, 5], warnings.Select(w => w.Arguments["Attempt"]));
        // Every warning names the limit that polling actually stopped at.
        Assert.All(warnings, w => Assert.Equal(StatusCalls.Count, w.Arguments["MaxAttempts"]));
        Assert.Equal(
            new Dictionary<string, object?>
            {
                ["RoomId"] = RoomA, ["PurgeId"] = "purge-a", ["Attempt"] = 1, ["MaxAttempts"] = 5, ["Error"] = "status unavailable"
            },
            warnings[0].Arguments);
    }

    // ---- A previous poll's late failure (#522) -------------------------------------------------------

    /// <summary>
    /// Room A's purge is polled with <paramref name="statusA"/>; room B has its own purge, which is reported as running.
    /// </summary>
    private IRenderedComponent<RoomDetails> RenderTwoPurgingRooms(Func<Task<OperationResult<SynapseAdminPurgeHistoryStatusResponse>>> statusA)
    {
        _rooms
            .On(nameof(IRoomService.GetActivePurgeId), args => (string)args[0]! == RoomA ? "purge-a" : "purge-b")
            .On(nameof(IRoomService.GetPurgeHistoryStatusAsync), args =>
                (string)args[0]! == "purge-a" ? statusA() : Task.FromResult(PurgeStatus("active")));
        var cut = RenderRoom(RoomA);
        cut.WaitForAssertion(() => Assert.Contains("Alpha Lounge", cut.Markup));
        return cut;
    }

    private void NavigateToRunningPurgeB(IRenderedComponent<RoomDetails> cut)
    {
        Navigate(cut, RoomB);
        cut.WaitForAssertion(() => Assert.Contains("Bravo Lounge", cut.Markup));
        cut.WaitForAssertion(() => Assert.Contains(StatusCalls, c => (string)c[0]! == "purge-b"));
        cut.WaitForAssertion(() => Assert.Equal(Localizer["PurgeStatusActive"].Value,
            Assert.Single(cut.FindAll(".mud-alert .mud-chip")).TextContent.Trim()));
    }

    /// <summary>Room B still shows its running purge, and nothing was cleared or reported.</summary>
    private async Task AssertRoomBPurgeUntouchedAsync(IRenderedComponent<RoomDetails> cut)
    {
        await Task.Delay(500); // the late answer is handled on a background poll
        Assert.Equal("purge-b", GetField<string>(cut.Instance, "activePurgeId"));
        Assert.Equal("active", GetField<string>(cut.Instance, "activePurgeStatus"));
        Assert.Contains(Localizer["PurgeInProgress"].Value, cut.Markup);
        Assert.Empty(ClearCalls);
        Assert.Empty(SnackbarCalls);
    }

    /// <summary>
    /// The issue's scenario: four failed status reads for room A, the fifth is held while the page moves to room B,
    /// which has a running purge, then fails. Takes about 20 s, because the poll interval is a constant.
    /// </summary>
    [Fact]
    public async Task FifthFailureForThePreviousRoom_AfterNavigation_KeepsTheCurrentRoomsPurge()
    {
        var fifthRequested = Pending<bool>();
        var fifth = Pending<OperationResult<SynapseAdminPurgeHistoryStatusResponse>>();
        var callsA = 0;
        var cut = RenderTwoPurgingRooms(() =>
        {
            if (Interlocked.Increment(ref callsA) < 5)
                return Task.FromResult(OperationResult<SynapseAdminPurgeHistoryStatusResponse>.Failure("status unavailable"));
            fifthRequested.TrySetResult(true);
            return fifth.Task;
        });
        await fifthRequested.Task.WaitAsync(TimeSpan.FromSeconds(30));

        NavigateToRunningPurgeB(cut);
        fifth.SetResult(OperationResult<SynapseAdminPurgeHistoryStatusResponse>.Failure("status unavailable"));

        await AssertRoomBPurgeUntouchedAsync(cut);
    }

    /// <summary>The catch-all path: room A's held status request throws after the page moved to room B.</summary>
    [Fact]
    public async Task ThrowingStatusRequestForThePreviousRoom_AfterNavigation_KeepsTheCurrentRoomsPurge()
    {
        var requested = Pending<bool>();
        var pending = Pending<OperationResult<SynapseAdminPurgeHistoryStatusResponse>>();
        var cut = RenderTwoPurgingRooms(() =>
        {
            requested.TrySetResult(true);
            return pending.Task;
        });
        await requested.Task.WaitAsync(TimeSpan.FromSeconds(10));

        NavigateToRunningPurgeB(cut);
        pending.SetException(new InvalidOperationException("boom"));

        await AssertRoomBPurgeUntouchedAsync(cut);
    }

    /// <summary>
    /// A new purge started in the same room replaces the polled one: a late error for the old purge keeps the new
    /// purge and reports nothing.
    /// </summary>
    [Fact]
    public async Task ThrowingStatusRequestForAnOlderPurge_KeepsTheNewPurgeInTheSameRoom()
    {
        var requested = Pending<bool>();
        var pending = Pending<OperationResult<SynapseAdminPurgeHistoryStatusResponse>>();
        _rooms
            .On(nameof(IRoomService.GetActivePurgeId), _ => "purge-a")
            .On(nameof(IRoomService.GetPurgeHistoryStatusAsync), args =>
            {
                if ((string)args[0]! != "purge-a") return Task.FromResult(PurgeStatus("active"));
                requested.TrySetResult(true);
                return pending.Task;
            });
        var dialog = Stub.Create<IDialogReference>(s => s.On("get_Result", _ =>
            Task.FromResult<DialogResult?>(DialogResult.Ok("purge-a2"))));
        DialogStub.On(nameof(IDialogService.ShowAsync), _ => Task.FromResult(dialog));
        var cut = RenderRoom(RoomA);
        cut.WaitForAssertion(() => Assert.Contains("Alpha Lounge", cut.Markup));
        await requested.Task.WaitAsync(TimeSpan.FromSeconds(10));

        await InvokeHandler(cut, "OpenPurgeHistoryDialog");
        Assert.Equal("purge-a2", GetField<string>(cut.Instance, "activePurgeId"));
        pending.SetException(new InvalidOperationException("boom"));
        await Task.Delay(500);

        Assert.Equal("purge-a2", GetField<string>(cut.Instance, "activePurgeId"));
        Assert.Empty(ClearCalls);
        Assert.Empty(SnackbarCalls);
    }
}
