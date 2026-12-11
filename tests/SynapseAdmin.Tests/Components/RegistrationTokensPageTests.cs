using System.Net;
using AngleSharp.Dom;
using Bunit;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;
using MudBlazor;
using SynapseAdmin.Components.Pages;
using SynapseAdmin.Gateways.Interfaces;
using SynapseAdmin.Interfaces;
using SynapseAdmin.Models;
using SynapseAdmin.Models.ViewModels;
using SynapseAdmin.Resources;
using Xunit;

namespace SynapseAdmin.Tests.Components;

/// <summary>
/// The registration tokens page (#695): the rows, their edit and delete buttons, and the page on a homeserver without
/// the admin API. <see cref="RegistrationTokensSnackbarTests"/> covers the actions' results.
/// </summary>
public sealed class RegistrationTokensPageTests : DetailPageTestBase
{
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(10);

    private readonly Stub _tokens;

    public RegistrationTokensPageTests()
    {
        Services.AddSingleton(Stub.Create<IRegistrationTokenService>(out _tokens));
        _tokens.On(nameof(IRegistrationTokenService.GetRegistrationTokensAsync), _ => Task.FromResult(
            OperationResult<List<RegistrationTokenViewModel>>.Ok(
            [
                new RegistrationTokenViewModel { Token = "first", Completed = 3, UsesAllowed = 10, Pending = 1 },
                new RegistrationTokenViewModel { Token = "second", Completed = 0, UsesAllowed = null, ExpiryTime = null }
            ])));
    }

    private IStringLocalizer<SharedResources> L => Services.GetRequiredService<IStringLocalizer<SharedResources>>();

    private static string Text(IElement element) => WebUtility.HtmlDecode(element.TextContent).Trim();

    /// <summary>The buttons of the row for <paramref name="token"/>: copy, edit, delete.</summary>
    private static IReadOnlyList<IElement> RowButtons(IRenderedComponent<RegistrationTokens> cut, string token) =>
        cut.FindAll("tbody tr").Single(tr => Text(tr.QuerySelector("td")!) == token).QuerySelectorAll("button").ToList();

    /// <summary>A row shows used and allowed uses ("Unlimited" without a cap), the pending count and "Never" without expiry.</summary>
    [Fact]
    public void Rows_ShowUsesPendingAndExpiry()
    {
        var cut = Render<RegistrationTokens>();

        var rows = cut.FindAll("tbody tr").Select(tr => tr.QuerySelectorAll("td").Select(Text).ToList()).ToList();
        Assert.Equal(["first", "3 / 10", "1", L["Never"].Value, string.Empty], rows[0]);
        Assert.Equal(["second", $"0 / {L["Unlimited"].Value}", "0", L["Never"].Value, string.Empty], rows[1]);
    }

    /// <summary>A row's edit button opens the edit dialog for that row's token.</summary>
    [Fact]
    public async Task EditButton_OpensTheEditDialogForItsRow()
    {
        CancelDialogs();
        var cut = Render<RegistrationTokens>();

        await cut.InvokeAsync(() => RowButtons(cut, "second")[1].ClickAsync(new MouseEventArgs())).WaitAsync(Timeout);

        var shown = Assert.Single(DialogStub.CallsTo(nameof(IDialogService.ShowAsync)));
        Assert.Equal(L["EditToken"].Value, shown[0]);
        var parameters = Assert.IsType<DialogParameters>(shown[1]);
        Assert.Equal("second", parameters.Get<string>(nameof(RegistrationTokenDialog.ExistingToken)));
        Assert.True(parameters.Get<bool>(nameof(RegistrationTokenDialog.IsEdit)));
    }

    /// <summary>A row's delete button asks to delete that row's token, and deletes it once confirmed.</summary>
    [Fact]
    public async Task DeleteButton_ConfirmsAndDeletesItsRowsToken()
    {
        var cut = Render<RegistrationTokens>();

        var click = cut.InvokeAsync(() => RowButtons(cut, "first")[2].ClickAsync(new MouseEventArgs()));
        cut.WaitForAssertion(() => Assert.Single(Confirmations));
        Assert.Equal(string.Format(L["DeleteTokenConfirmation"], "first"), Confirmations[0].Message);
        Confirmations[0].Result.SetResult(true);
        await click.WaitAsync(Timeout);

        var deleted = Assert.Single(_tokens.CallsTo(nameof(IRegistrationTokenService.DeleteRegistrationTokenAsync)));
        Assert.Equal("first", deleted[0]);
    }

    /// <summary>
    /// A homeserver without the admin API gets an alert instead of the toolbar and table, and no token read: the read
    /// would be refused, and its warning would repeat the alert.
    /// </summary>
    [Fact]
    public void WithoutAdminApi_ShowsTheAlertInsteadOfTheTable()
    {
        var gateway = Stub.Create<IMatrixGateway>(s => s.On("get_SupportsAdminApi", _ => false));
        Services.AddSingleton(Stub.Create<IMatrixSessionService>(s => s.On("get_Gateway", _ => gateway)));

        var cut = Render<RegistrationTokens>();

        Assert.Contains(L["RegistrationTokenApiRequired"].Value, Text(cut.Find(".mud-alert")));
        Assert.Empty(cut.FindAll("table"));
        Assert.DoesNotContain(cut.FindAll("button"), b => Text(b) == L["CreateToken"].Value);
        Assert.Empty(_tokens.Calls);
    }
}
