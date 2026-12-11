using System.Net;
using AngleSharp.Dom;
using Bunit;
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
/// The background updates page (#695): its status, the table of running updates and its empty state, and the page on a
/// homeserver without the admin API. <see cref="BackgroundUpdatesSnackbarTests"/> covers the actions' results.
/// </summary>
public sealed class BackgroundUpdatesPageTests : DetailPageTestBase
{
    private readonly Stub _updates;
    private Task<OperationResult<BackgroundUpdatesStatusViewModel>> _status = Status(enabled: true);

    public BackgroundUpdatesPageTests()
    {
        Services.AddSingleton(Stub.Create<IBackgroundUpdatesService>(out _updates));
        _updates.On(nameof(IBackgroundUpdatesService.GetStatusAsync), _ => _status);
    }

    private IStringLocalizer<SharedResources> L => Services.GetRequiredService<IStringLocalizer<SharedResources>>();

    private static Task<OperationResult<BackgroundUpdatesStatusViewModel>> Status(
        bool enabled, Dictionary<string, CurrentBackgroundUpdateViewModel>? current = null) =>
        Task.FromResult(OperationResult<BackgroundUpdatesStatusViewModel>.Ok(
            new BackgroundUpdatesStatusViewModel { Enabled = enabled, CurrentUpdates = current ?? [] }));

    private static string Text(IElement element) => WebUtility.HtmlDecode(element.TextContent).Trim();

    private static string Markup(IRenderedComponent<BackgroundUpdates> cut) => WebUtility.HtmlDecode(cut.Markup);

    /// <summary>The table lists each database's running update: name, items, duration in seconds and items per ms.</summary>
    [Fact]
    public void CurrentUpdates_ShowOneRowPerDatabase()
    {
        _status = Status(enabled: true, new()
        {
            ["main"] = new() { Name = "populate_stats_process_rooms", TotalItemCount = 1234, TotalDurationMs = 65_432, AverageItemsPerMs = 0.125 },
            ["state"] = new() { Name = "state_group_edges_unique_idx", TotalItemCount = 7, TotalDurationMs = 50, AverageItemsPerMs = 1.5 }
        });

        var cut = Render<BackgroundUpdates>();

        var rows = cut.FindAll("tbody tr").Select(tr => tr.QuerySelectorAll("td").Select(Text).ToList()).ToList();
        Assert.Equal(
            [
                ["main", "populate_stats_process_rooms", "1234", $"{65.432.ToString("N1")} s", $"{0.125.ToString("N2")} / ms"],
                ["state", "state_group_edges_unique_idx", "7", $"{0.05.ToString("N1")} s", $"{1.5.ToString("N2")} / ms"]
            ],
            rows);
        Assert.DoesNotContain(L["NoActiveUpdates"].Value, Markup(cut));
    }

    /// <summary>Without running updates, the card says so instead of showing a table.</summary>
    [Fact]
    public void NoCurrentUpdates_ShowsTheEmptyState()
    {
        var cut = Render<BackgroundUpdates>();

        Assert.Contains(L["NoActiveUpdates"].Value, Markup(cut));
        Assert.Empty(cut.FindAll("table"));
    }

    /// <summary>The status chip and the toggle button follow whether updates run or are paused.</summary>
    [Theory]
    [InlineData(true, "Active", "PauseBackgroundUpdates")]
    [InlineData(false, "Paused", "ResumeBackgroundUpdates")]
    public void Status_ShowsChipAndToggleForTheState(bool enabled, string chipKey, string buttonKey)
    {
        _status = Status(enabled);

        var cut = Render<BackgroundUpdates>();

        Assert.Equal(L[chipKey].Value, Text(cut.Find(".mud-chip")));
        Assert.Contains(cut.FindAll("button"), b => Text(b) == L[buttonKey].Value);
    }

    /// <summary>
    /// Without a status (the read failed, or the homeserver refused it, as Tuwunel does), the state shows as unknown and
    /// the pause/resume button is disabled, while the job buttons stay enabled.
    /// </summary>
    [Theory]
    [InlineData(Severity.Error)]
    [InlineData(Severity.Warning)]
    public void WithoutStatus_ShowsUnknownState_AndDisablesTheToggle(Severity severity)
    {
        _status = Task.FromResult(new OperationResult<BackgroundUpdatesStatusViewModel> { Success = false, Message = "No", Severity = severity });

        var cut = Render<BackgroundUpdates>();

        var statusCard = cut.FindAll(".mud-card")[0];
        Assert.Equal(L["UnknownValue"].Value, Text(statusCard.QuerySelector(".mud-chip")!));
        Assert.True(statusCard.QuerySelector("button")!.HasAttribute("disabled"));
        var triggers = cut.FindAll("button").Where(b => Text(b) == L["Trigger"].Value).ToList();
        Assert.Equal(2, triggers.Count);
        Assert.All(triggers, b => Assert.False(b.HasAttribute("disabled")));
    }

    /// <summary>While the first status read runs, the page shows a progress circle instead of the cards.</summary>
    [Fact]
    public void FirstLoad_ShowsProgress()
    {
        _status = Pending<OperationResult<BackgroundUpdatesStatusViewModel>>().Task;

        var cut = Render<BackgroundUpdates>();

        Assert.NotNull(cut.Find(".mud-progress-circular"));
        Assert.Empty(cut.FindAll(".mud-card"));
    }

    /// <summary>A homeserver without the admin API gets an alert instead of the cards, and no status read.</summary>
    [Fact]
    public void WithoutAdminApi_ShowsTheAlert_AndReadsNothing()
    {
        var gateway = Stub.Create<IMatrixGateway>(s => s.On("get_SupportsAdminApi", _ => false));
        Services.AddSingleton(Stub.Create<IMatrixSessionService>(s => s.On("get_Gateway", _ => gateway)));

        var cut = Render<BackgroundUpdates>();

        Assert.Contains(L["BackgroundUpdatesApiRequired"].Value, Text(cut.Find(".mud-alert")));
        Assert.Empty(cut.FindAll(".mud-card"));
        Assert.Empty(_updates.Calls);
    }
}
