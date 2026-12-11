using Microsoft.AspNetCore.Components.Server.ProtectedBrowserStorage;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.Extensions.Logging;
using SynapseAdmin.Services;
using SynapseAdmin.Tests.TestSupport;
using SynapseAdmin.TestSupport;
using Xunit;

namespace SynapseAdmin.Tests;

/// <summary>
/// <see cref="ThemeService"/> (#696): it restores the theme and dark mode from <see cref="ProtectedLocalStorage"/>, keeps
/// the defaults (default theme, dark mode) for an unknown theme or a storage failure, and persists each change and
/// raises <see cref="ThemeService.OnThemeChanged"/> for it. Themes are matched by ID. <see cref="ThemeDiscoveryTests"/>
/// covers which themes are offered.
/// </summary>
public sealed class ThemeServiceTests
{
    private readonly FakeLocalStorageJsRuntime _js = new();
    private readonly EphemeralDataProtectionProvider _protection = new();
    private readonly RecordingLogger<ThemeService> _logger = new();
    private readonly ThemeService _service;
    private int _changes;

    public ThemeServiceTests()
    {
        _service = CreateService();
        _service.OnThemeChanged += () => _changes++;
    }

    private ThemeService CreateService() => new(new ProtectedLocalStorage(_js, _protection), _logger);

    /// <summary>A theme other than the default one.</summary>
    private string OtherThemeId => _service.AvailableThemes.First(t => t.Id != "default").Id;

    /// <summary>Stores a theme and dark mode through a second service, as an earlier circuit would have.</summary>
    private async Task StoreAsync(string themeId, bool darkMode)
    {
        var earlier = CreateService();
        await earlier.SetThemeAsync(themeId);
        await earlier.ToggleDarkModeAsync(darkMode);
    }

    private IEnumerable<LogLevel> Levels => _logger.Entries.Select(e => e.Level);

    // ---- InitializeAsync -------------------------------------------------------------------------------------------

    [Fact]
    public async Task Initialize_WithNothingStored_KeepsTheDefaults_AndRaisesTheEvent()
    {
        await _service.InitializeAsync();

        Assert.Equal("default", _service.CurrentThemeId);
        Assert.True(_service.IsDarkMode);
        Assert.Equal(1, _changes);
    }

    [Fact]
    public async Task Initialize_RestoresTheStoredThemeAndDarkMode()
    {
        await StoreAsync(OtherThemeId, darkMode: false);

        await _service.InitializeAsync();

        Assert.Equal(OtherThemeId, _service.CurrentThemeId);
        Assert.Same(_service.AvailableThemes.Single(t => t.Id == OtherThemeId).Theme, _service.CurrentTheme);
        Assert.False(_service.IsDarkMode);
        Assert.Equal(1, _changes);
    }

    /// <summary>A stored ID that no theme has any more keeps the default theme; the dark mode is still restored.</summary>
    [Fact]
    public async Task Initialize_UnknownStoredTheme_KeepsTheDefaultTheme()
    {
        await StoreAsync(OtherThemeId, darkMode: false);
        // Overwrite the theme with an ID that no theme has, as an older version that offered it would have stored.
        await new ProtectedLocalStorage(_js, _protection).SetAsync("app_theme_id", "removed-theme");

        await _service.InitializeAsync();

        Assert.Equal("default", _service.CurrentThemeId);
        Assert.False(_service.IsDarkMode);
    }

    /// <summary>
    /// A storage failure keeps the defaults, logs an error and raises no event. The service stays uninitialized, so the
    /// next call reads again.
    /// </summary>
    [Fact]
    public async Task Initialize_StorageFailure_KeepsTheDefaults_AndTriesAgainNextTime()
    {
        await StoreAsync(OtherThemeId, darkMode: false);
        _js.ReadError = new InvalidOperationException("JavaScript interop calls cannot be issued at this time.");

        await _service.InitializeAsync();

        Assert.Equal("default", _service.CurrentThemeId);
        Assert.True(_service.IsDarkMode);
        Assert.Equal(0, _changes);
        var error = Assert.Single(_logger.Entries, e => e.Level == LogLevel.Error);
        Assert.Equal("Failed to initialize ThemeService from local storage.", error.Template);
        Assert.Same(_js.ReadError, error.Exception);

        _js.ReadError = null;
        await _service.InitializeAsync();

        Assert.Equal(OtherThemeId, _service.CurrentThemeId);
        Assert.Equal(1, _changes);
    }

    /// <summary>A value that this key ring can't decrypt (another key ring, or tampering) is a storage failure too.</summary>
    [Fact]
    public async Task Initialize_UnreadableStoredValue_KeepsTheDefaults()
    {
        await new ThemeService(new ProtectedLocalStorage(_js, new EphemeralDataProtectionProvider()), _logger)
            .SetThemeAsync(OtherThemeId);

        await _service.InitializeAsync();

        Assert.Equal("default", _service.CurrentThemeId);
        Assert.Contains(LogLevel.Error, Levels);
    }

    /// <summary>Once initialized, the service doesn't read the storage again.</summary>
    [Fact]
    public async Task Initialize_Twice_ReadsOnce()
    {
        await _service.InitializeAsync();
        await StoreAsync(OtherThemeId, darkMode: false);

        await _service.InitializeAsync();

        Assert.Equal("default", _service.CurrentThemeId);
        Assert.Equal(1, _changes);
    }

    // ---- SetThemeAsync ---------------------------------------------------------------------------------------------

    [Fact]
    public async Task SetTheme_SwitchesPersistsAndRaisesTheEvent()
    {
        await _service.SetThemeAsync(OtherThemeId);

        Assert.Equal(OtherThemeId, _service.CurrentThemeId);
        Assert.Equal(1, _changes);
        var next = CreateService();
        await next.InitializeAsync();
        Assert.Equal(OtherThemeId, next.CurrentThemeId);
    }

    /// <summary>The current theme or an unknown ID changes nothing: no write, no event.</summary>
    [Theory]
    [InlineData("default")]
    [InlineData("no-such-theme")]
    public async Task SetTheme_CurrentOrUnknownTheme_ChangesNothing(string themeId)
    {
        await _service.SetThemeAsync(themeId);

        Assert.Equal("default", _service.CurrentThemeId);
        Assert.Equal(0, _changes);
        Assert.Empty(_js.Keys);
    }

    /// <summary>A theme that can't be stored still applies for this circuit, with a warning in the log.</summary>
    [Fact]
    public async Task SetTheme_PersistenceFailure_StillSwitches_AndWarns()
    {
        _js.WriteError = new InvalidOperationException("circuit gone");

        await _service.SetThemeAsync(OtherThemeId);

        Assert.Equal(OtherThemeId, _service.CurrentThemeId);
        Assert.Equal(1, _changes);
        var warning = Assert.Single(_logger.Entries, e => e.Level == LogLevel.Warning);
        Assert.Equal("Failed to persist theme preference to local storage.", warning.Template);
        Assert.Same(_js.WriteError, warning.Exception);
    }

    // ---- Dark mode -------------------------------------------------------------------------------------------------

    [Fact]
    public async Task ToggleDarkMode_SwitchesPersistsAndRaisesTheEvent()
    {
        await _service.ToggleDarkModeAsync(false);

        Assert.False(_service.IsDarkMode);
        Assert.Equal(1, _changes);
        var next = CreateService();
        await next.InitializeAsync();
        Assert.False(next.IsDarkMode);
    }

    [Fact]
    public async Task ToggleDarkMode_ToTheCurrentValue_ChangesNothing()
    {
        await _service.ToggleDarkModeAsync(true);

        Assert.True(_service.IsDarkMode);
        Assert.Equal(0, _changes);
        Assert.Empty(_js.Keys);
    }

    [Fact]
    public async Task ToggleDarkMode_PersistenceFailure_StillSwitches_AndWarns()
    {
        _js.WriteError = new InvalidOperationException("circuit gone");

        await _service.ToggleDarkModeAsync(false);

        Assert.False(_service.IsDarkMode);
        Assert.Equal(1, _changes);
        var warning = Assert.Single(_logger.Entries, e => e.Level == LogLevel.Warning);
        Assert.Equal("Failed to persist dark mode preference to local storage.", warning.Template);
    }

    /// <summary>
    /// The setter, which the layout's theme provider binds to, raises the event only for a change and stores nothing:
    /// only <see cref="ThemeService.ToggleDarkModeAsync"/> persists.
    /// </summary>
    [Fact]
    public void IsDarkModeSetter_RaisesTheEventOnlyForAChange_AndStoresNothing()
    {
        _service.IsDarkMode = true;
        Assert.Equal(0, _changes);

        _service.IsDarkMode = false;

        Assert.Equal(1, _changes);
        Assert.Empty(_js.Keys);
    }
}
