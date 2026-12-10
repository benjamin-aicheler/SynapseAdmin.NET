using System.Net;
using System.Text.RegularExpressions;
using Bunit;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Logging.Abstractions;
using MudBlazor;
using SynapseAdmin.Components.Pages;
using SynapseAdmin.Interfaces;
using SynapseAdmin.Models;
using SynapseAdmin.Models.ViewModels;
using SynapseAdmin.Resources;
using SynapseAdmin.Services;
using SynapseAdmin.Tests.TestSupport;
using Xunit;

namespace SynapseAdmin.Tests.Components;

/// <summary>
/// The Purge history dialog (#690): the point it purges up to, a local date and time converted in the user's time zone
/// or a trimmed event ID, the preselection from the room page, the validation that keeps an incomplete purge from being
/// sent, and how a failed purge or Cancel leaves the dialog. The browser's time zone is America/New_York (UTC-5, UTC-4
/// in summer), so a conversion in UTC or the server's zone fails. The snackbar of each result is covered by
/// <see cref="DialogSnackbarTests"/>, and the active purge ID by <see cref="TimeZoneAndPurgeTimestampTests"/>.
/// </summary>
public class PurgeHistoryDialogTests : DetailPageTestBase
{
    private const string RoomId = "!room:hs";
    private static readonly TimeZoneInfo NewYork = TimeZoneInfo.FindSystemTimeZoneById("America/New_York");

    private readonly Stub _rooms;
    private OperationResult<string> _result = new() { Success = true, Message = "Done", Severity = Severity.Success, Data = "purge-1" };

    public PurgeHistoryDialogTests()
    {
        Services.AddSingleton(Stub.Create<IRoomService>(out _rooms));
        _rooms.On(nameof(IRoomService.PurgeRoomHistoryAsync), _ => Task.FromResult(_result));
        Services.AddSingleton<ITimeZoneService>(
            new TimeZoneService(new BrowserTimeZoneJsRuntime("America/New_York"), NullLogger<TimeZoneService>.Instance));
        // Replaces the base class's dialog stub: only a real dialog instance renders a dialog's form.
        Services.AddScoped<IDialogService, DialogService>();
    }

    private IStringLocalizer<SharedResources> L => Services.GetRequiredService<IStringLocalizer<SharedResources>>();

    private async Task<(IRenderedComponent<PurgeHistoryDialog> Dialog, IDialogReference Reference)> ShowAsync(
        string? preselectedEventId = null, DateTimeOffset? preselectedTimestamp = null)
    {
        var provider = Render<MudDialogProvider>();
        IDialogReference reference = null!;
        var parameters = new DialogParameters
        {
            [nameof(PurgeHistoryDialog.RoomId)] = RoomId,
            [nameof(PurgeHistoryDialog.PreselectedEventId)] = preselectedEventId,
            [nameof(PurgeHistoryDialog.PreselectedTimestamp)] = preselectedTimestamp,
        };
        await provider.InvokeAsync(async () => reference = await Services.GetRequiredService<IDialogService>()
            .ShowAsync<PurgeHistoryDialog>("Dialog", parameters));
        var dialog = provider.FindComponent<PurgeHistoryDialog>();
        dialog.WaitForElement("input");
        return (dialog, reference);
    }

    private static Task SetDateAsync(IRenderedComponent<PurgeHistoryDialog> dialog, DateTime? date) =>
        dialog.InvokeAsync(() => dialog.FindComponent<MudDatePicker>().Instance.DateChanged.InvokeAsync(date));

    private static Task SetTimeAsync(IRenderedComponent<PurgeHistoryDialog> dialog, TimeSpan? time) =>
        dialog.InvokeAsync(() => dialog.FindComponent<MudTimePicker>().Instance.TimeChanged.InvokeAsync(time));

    private static void ChooseEventMode(IRenderedComponent<PurgeHistoryDialog> dialog)
    {
        dialog.FindAll("input[type=radio]")[1].Click();
        dialog.WaitForAssertion(() => Assert.Empty(dialog.FindComponents<MudDatePicker>()));
    }

    private static AngleSharp.Dom.IElement PurgeButton(IRenderedComponent<PurgeHistoryDialog> dialog) =>
        dialog.FindAll(".mud-dialog-actions button")[^1];

    /// <summary>Waits until the form allows the purge, clicks it and returns the request the dialog sent.</summary>
    private PurgeHistoryViewModel Purge(IRenderedComponent<PurgeHistoryDialog> dialog)
    {
        dialog.WaitForAssertion(() => Assert.False(PurgeButton(dialog).HasAttribute("disabled")));
        PurgeButton(dialog).Click();
        dialog.WaitForAssertion(() => Assert.Single(_rooms.CallsTo(nameof(IRoomService.PurgeRoomHistoryAsync))));
        var args = _rooms.CallsTo(nameof(IRoomService.PurgeRoomHistoryAsync))[0];
        Assert.Equal(RoomId, args[0]);
        return Assert.IsType<PurgeHistoryViewModel>(args[1]);
    }

    private static string Text(IRenderedComponent<PurgeHistoryDialog> dialog) =>
        Regex.Replace(WebUtility.HtmlDecode(dialog.Markup), @"\s+", " ");

    private static long Ms(int year, int month, int day, int hour, int minute) =>
        new DateTimeOffset(year, month, day, hour, minute, 0, TimeSpan.Zero).ToUnixTimeMilliseconds();

    [Fact]
    public async Task Date_IsConvertedFromTheUsersTimeZone_AndShownWithItsUtcPreview()
    {
        var (dialog, _) = await ShowAsync();
        await SetDateAsync(dialog, new DateTime(2026, 1, 15));
        await SetTimeAsync(dialog, new TimeSpan(12, 0, 0));

        dialog.WaitForAssertion(() => Assert.Contains("America/New_York (UTC-05:00) (2026-01-15 17:00 UTC)", Text(dialog)));
        Assert.DoesNotContain(L["AmbiguousLocalTimeNote"].Value, Text(dialog));
        var request = Purge(dialog);

        Assert.Equal(Ms(2026, 1, 15, 17, 0), request.PurgeUpToTs);
        Assert.Null(request.PurgeUpToEventId);
        Assert.False(request.DeleteLocalEvents);
    }

    /// <summary>A summer date uses the summer offset of that date, not today's.</summary>
    [Fact]
    public async Task Date_InSummer_UsesTheSummerOffset()
    {
        var (dialog, _) = await ShowAsync();
        await SetDateAsync(dialog, new DateTime(2026, 7, 1));
        await SetTimeAsync(dialog, new TimeSpan(9, 30, 0));

        dialog.WaitForAssertion(() => Assert.Contains("America/New_York (UTC-04:00) (2026-07-01 13:30 UTC)", Text(dialog)));
        Assert.Equal(Ms(2026, 7, 1, 13, 30), Purge(dialog).PurgeUpToTs);
    }

    /// <summary>
    /// 01:30 on the night clocks go back happens twice. The dialog notes it and purges up to the earlier occurrence,
    /// which is still summer time (UTC-4).
    /// </summary>
    [Fact]
    public async Task Date_InTheRepeatedHour_NotesIt_AndPurgesUpToTheEarlierOccurrence()
    {
        var (dialog, _) = await ShowAsync();
        await SetDateAsync(dialog, new DateTime(2026, 11, 1));
        await SetTimeAsync(dialog, new TimeSpan(1, 30, 0));

        dialog.WaitForAssertion(() => Assert.Contains(L["AmbiguousLocalTimeNote"].Value, Text(dialog)));
        Assert.Contains("(2026-11-01 05:30 UTC)", Text(dialog));
        Assert.Equal(Ms(2026, 11, 1, 5, 30), Purge(dialog).PurgeUpToTs);
    }

    [Fact]
    public async Task DeleteLocalEvents_IsSentWhenSwitchedOn()
    {
        var (dialog, _) = await ShowAsync();
        dialog.Find("input[type=checkbox]").Change(true);

        Assert.True(Purge(dialog).DeleteLocalEvents);
    }

    [Fact]
    public async Task Event_IsSentTrimmed_WithoutATimestamp()
    {
        var (dialog, _) = await ShowAsync();
        ChooseEventMode(dialog);
        dialog.Find("input[type=text]").Change("  $event:hs \t");

        var request = Purge(dialog);

        Assert.Equal("$event:hs", request.PurgeUpToEventId);
        Assert.Null(request.PurgeUpToTs);
    }

    /// <summary>
    /// The required fields keep an incomplete purge from being sent: the button stays disabled, Submit does nothing and
    /// the field shows its error. A blank event ID counts as none. The form stops Submit before its own checks, so their
    /// warning snackbars never show.
    /// </summary>
    [Theory]
    [InlineData("no date")]
    [InlineData("no time")]
    [InlineData("no event")]
    [InlineData("blank event")]
    public async Task IncompletePurgePoint_IsNotSent(string missing)
    {
        var (dialog, _) = await ShowAsync();
        switch (missing)
        {
            case "no date":
                await SetDateAsync(dialog, null);
                break;
            case "no time":
                await SetTimeAsync(dialog, null);
                break;
            default:
                ChooseEventMode(dialog);
                dialog.Find("input[type=text]").Change(missing == "blank event" ? "   " : "");
                break;
        }

        await InvokeHandler(dialog, "Submit");

        dialog.WaitForAssertion(() => Assert.Contains(L["PurgeUpToRequired"].Value, Text(dialog)));
        Assert.True(PurgeButton(dialog).HasAttribute("disabled"));
        Assert.Empty(_rooms.CallsTo(nameof(IRoomService.PurgeRoomHistoryAsync)));
        AssertSnackbars();
    }

    /// <summary>Without a preselection, the dialog proposes "now" in the user's time zone, to the minute.</summary>
    [Fact]
    public async Task WithoutPreselection_ProposesNowInTheUsersTimeZone()
    {
        var before = TimeZoneInfo.ConvertTime(DateTimeOffset.UtcNow, NewYork);
        var (dialog, _) = await ShowAsync();
        var after = TimeZoneInfo.ConvertTime(DateTimeOffset.UtcNow, NewYork);

        var proposed = GetField<DateTime?>(dialog.Instance, "selectedDate")!.Value.Add(GetField<TimeSpan?>(dialog.Instance, "selectedTime")!.Value);
        Assert.Equal("date", GetField<string>(dialog.Instance, "purgeType"));
        Assert.InRange(proposed, Minute(before), Minute(after));
        Assert.Equal(0, proposed.Second);

        static DateTime Minute(DateTimeOffset t) => new(t.Year, t.Month, t.Day, t.Hour, t.Minute, 0);
    }

    /// <summary>An event chosen on the room page opens the dialog in event mode with that event.</summary>
    [Fact]
    public async Task PreselectedEvent_OpensInEventMode()
    {
        var (dialog, _) = await ShowAsync(preselectedEventId: "$picked:hs");

        Assert.Empty(dialog.FindComponents<MudDatePicker>());
        Assert.Equal("$picked:hs", Purge(dialog).PurgeUpToEventId);
    }

    /// <summary>
    /// A timestamp chosen on the room page is shown in the user's time zone and sent back unchanged, to the millisecond,
    /// although the pickers show only minutes.
    /// </summary>
    [Fact]
    public async Task PreselectedTimestamp_IsShownLocally_AndSentBackUnchanged()
    {
        var timestamp = new DateTimeOffset(2026, 1, 15, 17, 0, 30, 250, TimeSpan.Zero);

        var (dialog, _) = await ShowAsync(preselectedTimestamp: timestamp);

        Assert.Equal(new DateTime(2026, 1, 15), GetField<DateTime?>(dialog.Instance, "selectedDate"));
        Assert.Equal(new TimeSpan(0, 12, 0, 30, 250), GetField<TimeSpan?>(dialog.Instance, "selectedTime"));
        Assert.Equal(timestamp.ToUnixTimeMilliseconds(), Purge(dialog).PurgeUpToTs);
    }

    /// <summary>An event preselection wins over a timestamp.</summary>
    [Fact]
    public async Task PreselectedEventAndTimestamp_UsesTheEvent()
    {
        var (dialog, _) = await ShowAsync(preselectedEventId: "$picked:hs", preselectedTimestamp: DateTimeOffset.UnixEpoch);

        var request = Purge(dialog);

        Assert.Equal("$picked:hs", request.PurgeUpToEventId);
        Assert.Null(request.PurgeUpToTs);
    }

    /// <summary>A started purge closes the dialog with its purge ID, which the room page then follows.</summary>
    [Fact]
    public async Task Started_ClosesWithThePurgeId()
    {
        var (dialog, reference) = await ShowAsync();

        Purge(dialog);

        var result = await reference.Result.WaitAsync(TimeSpan.FromSeconds(10));
        Assert.False(result!.Canceled);
        Assert.Equal("purge-1", result.Data);
        Assert.Equal(new object?[] { RoomId, "purge-1" }, Assert.Single(_rooms.CallsTo(nameof(IRoomService.SetActivePurgeId))));
    }

    /// <summary>A failed purge leaves the dialog open, so the admin can correct and retry, and tracks nothing.</summary>
    [Fact]
    public async Task Failed_KeepsTheDialogOpen()
    {
        _result = new OperationResult<string> { Success = false, Message = "Failed", Severity = Severity.Error };
        var (dialog, reference) = await ShowAsync();

        Purge(dialog);

        dialog.WaitForAssertion(() => Assert.False(PurgeButton(dialog).HasAttribute("disabled")));
        Assert.False(reference.Result.IsCompleted);
        Assert.Empty(_rooms.CallsTo(nameof(IRoomService.SetActivePurgeId)));
    }

    [Fact]
    public async Task Cancel_ClosesWithoutPurging()
    {
        var (dialog, reference) = await ShowAsync();

        dialog.FindAll(".mud-dialog-actions button")[0].Click();

        var result = await reference.Result.WaitAsync(TimeSpan.FromSeconds(10));
        Assert.True(result!.Canceled);
        Assert.Empty(_rooms.CallsTo(nameof(IRoomService.PurgeRoomHistoryAsync)));
    }
}
