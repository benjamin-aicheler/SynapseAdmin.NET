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
/// The Renew account dialog (#690): the server's default period or a custom expiry, a local date and time converted in
/// the user's time zone, the date it proposes, renewal emails, and how a failed renewal or Cancel leaves the dialog. The
/// browser's time zone is America/New_York (UTC-5, UTC-4 in summer), so a conversion in UTC or the server's zone fails.
/// The snackbar of each result is covered by <see cref="DialogSnackbarTests"/>.
/// </summary>
public class RenewAccountDialogTests : DetailPageTestBase
{
    private const string UserId = "@alice:hs";
    private static readonly TimeZoneInfo NewYork = TimeZoneInfo.FindSystemTimeZoneById("America/New_York");

    private readonly Stub _users;
    private OperationResult<long> _result = new() { Success = true, Message = "Renewed", Severity = Severity.Success, Data = 1800000000000 };

    public RenewAccountDialogTests()
    {
        Services.AddSingleton(Stub.Create<IUserService>(out _users));
        _users.On(nameof(IUserService.RenewAccountValidityAsync), _ => Task.FromResult(_result));
        Services.AddSingleton<ITimeZoneService>(
            new TimeZoneService(new BrowserTimeZoneJsRuntime("America/New_York"), NullLogger<TimeZoneService>.Instance));
        // Replaces the base class's dialog stub: only a real dialog instance renders a dialog's form.
        Services.AddScoped<IDialogService, DialogService>();
    }

    private IStringLocalizer<SharedResources> L => Services.GetRequiredService<IStringLocalizer<SharedResources>>();

    private async Task<(IRenderedComponent<RenewAccountDialog> Dialog, IDialogReference Reference)> ShowAsync(DateTimeOffset? currentExpiration = null)
    {
        var provider = Render<MudDialogProvider>();
        IDialogReference reference = null!;
        var parameters = new DialogParameters
        {
            [nameof(RenewAccountDialog.UserId)] = UserId,
            [nameof(RenewAccountDialog.CurrentExpirationTimestamp)] = currentExpiration,
        };
        await provider.InvokeAsync(async () => reference = await Services.GetRequiredService<IDialogService>()
            .ShowAsync<RenewAccountDialog>("Dialog", parameters));
        var dialog = provider.FindComponent<RenewAccountDialog>();
        dialog.WaitForElement("input");
        return (dialog, reference);
    }

    private static void ChooseCustomExpiry(IRenderedComponent<RenewAccountDialog> dialog)
    {
        dialog.FindAll("input[type=radio]")[1].Click();
        dialog.WaitForElement(".mud-picker");
    }

    private static Task SetDateAsync(IRenderedComponent<RenewAccountDialog> dialog, DateTime? date) =>
        dialog.InvokeAsync(() => dialog.FindComponent<MudDatePicker>().Instance.DateChanged.InvokeAsync(date));

    private static Task SetTimeAsync(IRenderedComponent<RenewAccountDialog> dialog, TimeSpan? time) =>
        dialog.InvokeAsync(() => dialog.FindComponent<MudTimePicker>().Instance.TimeChanged.InvokeAsync(time));

    private static AngleSharp.Dom.IElement RenewButton(IRenderedComponent<RenewAccountDialog> dialog) =>
        dialog.FindAll(".mud-dialog-actions button")[^1];

    /// <summary>Waits until the form allows the renewal, clicks it and returns the request the dialog sent.</summary>
    private AccountValidityRenewViewModel Renew(IRenderedComponent<RenewAccountDialog> dialog)
    {
        dialog.WaitForAssertion(() => Assert.False(RenewButton(dialog).HasAttribute("disabled")));
        RenewButton(dialog).Click();
        dialog.WaitForAssertion(() => Assert.Single(_users.CallsTo(nameof(IUserService.RenewAccountValidityAsync))));
        return Assert.IsType<AccountValidityRenewViewModel>(_users.CallsTo(nameof(IUserService.RenewAccountValidityAsync))[0][0]);
    }

    private static string Text(IRenderedComponent<RenewAccountDialog> dialog) =>
        Regex.Replace(WebUtility.HtmlDecode(dialog.Markup), @"\s+", " ");

    private static DateTime ProposedLocal(IRenderedComponent<RenewAccountDialog> dialog) =>
        GetField<DateTime?>(dialog.Instance, "selectedDate")!.Value.Add(GetField<TimeSpan?>(dialog.Instance, "selectedTime")!.Value);

    private static DateTime Minute(DateTimeOffset t) => new(t.Year, t.Month, t.Day, t.Hour, t.Minute, 0);

    /// <summary>By default the server's period applies: no expiry is sent, and renewal emails stay on.</summary>
    [Fact]
    public async Task Default_SendsNoExpiry_AndKeepsRenewalEmails()
    {
        var (dialog, _) = await ShowAsync();

        Assert.DoesNotContain("America/New_York", Text(dialog));
        var request = Renew(dialog);

        Assert.Equal(UserId, request.UserId);
        Assert.Null(request.ExpirationTs);
        Assert.True(request.EnableRenewalEmails);
    }

    [Fact]
    public async Task RenewalEmails_SwitchedOff_AreSentAsFalse()
    {
        var (dialog, _) = await ShowAsync();
        dialog.Find("input[type=checkbox]").Change(false);

        Assert.False(Renew(dialog).EnableRenewalEmails);
    }

    [Fact]
    public async Task CustomExpiry_IsConvertedFromTheUsersTimeZone_AndShownWithItsUtcPreview()
    {
        var (dialog, _) = await ShowAsync();
        ChooseCustomExpiry(dialog);
        await SetDateAsync(dialog, new DateTime(2027, 1, 15));
        await SetTimeAsync(dialog, new TimeSpan(12, 0, 0));

        dialog.WaitForAssertion(() => Assert.Contains("America/New_York (UTC-05:00) (2027-01-15 17:00 UTC)", Text(dialog)));
        Assert.DoesNotContain(L["AmbiguousLocalTimeNote"].Value, Text(dialog));

        Assert.Equal(new DateTimeOffset(2027, 1, 15, 17, 0, 0, TimeSpan.Zero).ToUnixTimeMilliseconds(), Renew(dialog).ExpirationTs);
    }

    /// <summary>01:30 on the night clocks go back happens twice: the dialog notes it and takes the earlier occurrence (UTC-4).</summary>
    [Fact]
    public async Task CustomExpiry_InTheRepeatedHour_NotesIt_AndUsesTheEarlierOccurrence()
    {
        var (dialog, _) = await ShowAsync();
        ChooseCustomExpiry(dialog);
        await SetDateAsync(dialog, new DateTime(2026, 11, 1));
        await SetTimeAsync(dialog, new TimeSpan(1, 30, 0));

        dialog.WaitForAssertion(() => Assert.Contains(L["AmbiguousLocalTimeNote"].Value, Text(dialog)));
        Assert.Contains("America/New_York (UTC-04:00) (2026-11-01 05:30 UTC)", Text(dialog));
        Assert.Equal(new DateTimeOffset(2026, 11, 1, 5, 30, 0, TimeSpan.Zero).ToUnixTimeMilliseconds(), Renew(dialog).ExpirationTs);
    }

    /// <summary>
    /// The required pickers keep an incomplete custom expiry from being sent: the button stays disabled, Submit does nothing
    /// and the field shows <c>InvalidDateOrTime</c>. The form stops Submit before the dialog's own check, so its warning
    /// snackbar never shows.
    /// </summary>
    [Theory]
    [InlineData("no date")]
    [InlineData("no time")]
    public async Task CustomExpiry_Incomplete_IsNotSent(string missing)
    {
        var (dialog, _) = await ShowAsync();
        ChooseCustomExpiry(dialog);
        if (missing == "no date") await SetDateAsync(dialog, null);
        else await SetTimeAsync(dialog, null);

        await InvokeHandler(dialog, "Submit");

        dialog.WaitForAssertion(() => Assert.Contains(L["InvalidDateOrTime"].Value, Text(dialog)));
        Assert.True(RenewButton(dialog).HasAttribute("disabled"));
        Assert.Empty(_users.CallsTo(nameof(IUserService.RenewAccountValidityAsync)));
        AssertSnackbars();
    }

    /// <summary>A future expiry is proposed as it is, in the user's time zone and to the minute.</summary>
    [Fact]
    public async Task FutureExpiry_IsProposed()
    {
        var expiry = DateTimeOffset.UtcNow.AddDays(100).AddSeconds(30);

        var (dialog, _) = await ShowAsync(expiry);

        Assert.Equal(Minute(TimeZoneInfo.ConvertTime(expiry, NewYork)), ProposedLocal(dialog));
    }

    /// <summary>Without an expiry, or with one that has passed, the dialog proposes 30 days from now, to the minute.</summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task NoOrPastExpiry_Proposes30DaysFromNow(bool pastExpiry)
    {
        var before = TimeZoneInfo.ConvertTime(DateTimeOffset.UtcNow, NewYork).AddDays(30);
        var (dialog, _) = await ShowAsync(pastExpiry ? DateTimeOffset.UtcNow.AddDays(-1) : null);
        var after = TimeZoneInfo.ConvertTime(DateTimeOffset.UtcNow, NewYork).AddDays(30);

        Assert.InRange(ProposedLocal(dialog), Minute(before), Minute(after));
    }

    [Fact]
    public async Task Renewed_ClosesWithTheNewExpiry()
    {
        var (dialog, reference) = await ShowAsync();

        Renew(dialog);

        var result = await reference.Result.WaitAsync(TimeSpan.FromSeconds(10));
        Assert.False(result!.Canceled);
        Assert.Equal(1800000000000L, result.Data);
    }

    /// <summary>A failed renewal leaves the dialog open, so the admin can correct and retry.</summary>
    [Fact]
    public async Task Failed_KeepsTheDialogOpen()
    {
        _result = new OperationResult<long> { Success = false, Message = "Failed", Severity = Severity.Error };
        var (dialog, reference) = await ShowAsync();

        Renew(dialog);

        dialog.WaitForAssertion(() => Assert.False(RenewButton(dialog).HasAttribute("disabled")));
        Assert.False(reference.Result.IsCompleted);
    }

    [Fact]
    public async Task Cancel_ClosesWithoutRenewing()
    {
        var (dialog, reference) = await ShowAsync();

        dialog.FindAll(".mud-dialog-actions button")[0].Click();

        var result = await reference.Result.WaitAsync(TimeSpan.FromSeconds(10));
        Assert.True(result!.Canceled);
        Assert.Empty(_users.CallsTo(nameof(IUserService.RenewAccountValidityAsync)));
    }
}
