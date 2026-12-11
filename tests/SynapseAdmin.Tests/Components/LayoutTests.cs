using System.Net;
using AngleSharp.Dom;
using Bunit;
using Bunit.TestDoubles;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.DependencyInjection;
using MudBlazor;
using MudBlazor.Extensions;
using SynapseAdmin.Components;
using SynapseAdmin.Components.Layout;
using SynapseAdmin.Infrastructure.Themes;
using SynapseAdmin.Interfaces;
using Xunit;

namespace SynapseAdmin.Tests.Components;

/// <summary>
/// The layout and its app bar (#696). <see cref="MainLayout"/> initializes the theme and the user's time zone after its
/// first render, passes the theme and dark mode to MudBlazor and re-renders on each theme change. The theme selector
/// switches themes through <see cref="IThemeService"/>, and the language selector reloads through
/// <c>/Culture/Set</c>, which stores the culture and returns to the page.
/// </summary>
public sealed class LayoutTests : DetailPageTestBase
{
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(10);

    private readonly FakeThemeService _theme = new();
    private readonly Stub _timeZone;

    public LayoutTests()
    {
        Services.AddSingleton<IThemeService>(_theme);
        Services.AddSingleton(Stub.Create<ITimeZoneService>(out _timeZone));
        // The layout renders MudBlazor's dialog and snackbar providers, which need the real services, not the stubs.
        Services.AddScoped<IDialogService, DialogService>();
        Services.AddScoped<ISnackbar, SnackbarService>();
        // The menu has its own tests (NavMenuTests) and services.
        ComponentFactories.AddStub<NavMenu>();
    }

    private BunitNavigationManager Navigation => (BunitNavigationManager)Services.GetRequiredService<NavigationManager>();

    private IRenderedComponent<MainLayout> RenderLayout() =>
        Render<MainLayout>(p => p.Add(x => x.Body, (RenderFragment)(b => b.AddMarkupContent(0, "<p id=\"body\">page body</p>"))));

    /// <summary>Renders <typeparamref name="TMenu"/> with a popover provider and opens its menu.</summary>
    private async Task<IRenderedComponent<IComponent>> OpenMenuAsync<TMenu>() where TMenu : IComponent
    {
        var cut = Render(b =>
        {
            b.OpenComponent<MudPopoverProvider>(0);
            b.CloseComponent();
            b.OpenComponent<TMenu>(1);
            b.CloseComponent();
        });
        await cut.InvokeAsync(() => cut.Find(".mud-menu button").ClickAsync(new MouseEventArgs())).WaitAsync(Timeout);
        cut.WaitForAssertion(() => Assert.NotEmpty(cut.FindAll(".mud-menu-item")));
        return cut;
    }

    private static IElement MenuItem(IRenderedComponent<IComponent> cut, string text) =>
        cut.FindAll(".mud-menu-item").Single(i => WebUtility.HtmlDecode(i.TextContent).Trim() == text);

    private static Task ClickAsync(IRenderedComponent<IComponent> cut, IElement element) =>
        cut.InvokeAsync(() => element.ClickAsync(new MouseEventArgs())).WaitAsync(Timeout);

    // ---- MainLayout ------------------------------------------------------------------------------------------------

    /// <summary>After the first render the layout initializes the theme, then the time zone, once; later renders don't.</summary>
    [Fact]
    public void FirstRender_InitializesThemeThenTimeZone_Once()
    {
        _timeZone.On(nameof(ITimeZoneService.InitializeAsync), _ =>
        {
            Assert.Equal(1, _theme.Initializations);
            return Task.CompletedTask;
        });

        var cut = RenderLayout();
        cut.Render();

        Assert.Equal(1, _theme.Initializations);
        Assert.Single(_timeZone.CallsTo(nameof(ITimeZoneService.InitializeAsync)));
        Assert.Equal("page body", cut.Find("#body").TextContent);
    }

    /// <summary>MudBlazor's theme provider gets the service's theme and dark mode.</summary>
    [Fact]
    public void ThemeProvider_GetsTheServicesThemeAndDarkMode()
    {
        _theme.IsDarkMode = false;

        var cut = RenderLayout();

        var provider = cut.FindComponent<MudThemeProvider>().Instance;
        Assert.Same(_theme.CurrentTheme, provider.Theme);
        Assert.False(provider.GetState(x => x.IsDarkMode));
    }

    /// <summary>A theme change, from anywhere, re-renders the layout with the new theme.</summary>
    [Fact]
    public async Task ThemeChange_RerendersWithTheNewTheme()
    {
        var cut = RenderLayout();
        var nord = _theme.AvailableThemes[1];

        await cut.InvokeAsync(() => _theme.SetThemeAsync(nord.Id));

        Assert.Same(nord.Theme, cut.FindComponent<MudThemeProvider>().Instance.Theme);
    }

    /// <summary>The dark mode button sends the opposite of the current mode to the service.</summary>
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task DarkModeButton_TogglesThroughTheService(bool darkMode)
    {
        _theme.IsDarkMode = darkMode;
        var cut = RenderLayout();

        await cut.InvokeAsync(() => cut.Find("button[title='Toggle Light/Dark Mode']").ClickAsync(new MouseEventArgs())).WaitAsync(Timeout);

        Assert.Equal([!darkMode], _theme.DarkModeToggles);
        Assert.Equal(!darkMode, cut.FindComponent<MudThemeProvider>().Instance.GetState(x => x.IsDarkMode));
    }

    /// <summary>
    /// The menu button closes and opens the navigation drawer. The drawer may start closed (MudBlazor closes it on a
    /// screen it takes for small, as in bUnit), so each click is checked against the state before it.
    /// </summary>
    [Fact]
    public async Task MenuButton_TogglesTheDrawer()
    {
        var cut = RenderLayout();
        var drawer = cut.FindComponent<MudDrawer>();

        foreach (var _ in Enumerable.Range(0, 2))
        {
            var before = GetField<bool>(cut.Instance, "_drawerOpen");
            Assert.Equal(before, drawer.Instance.GetState(x => x.Open));

            await cut.InvokeAsync(() => cut.Find(".mud-appbar button").ClickAsync(new MouseEventArgs())).WaitAsync(Timeout);

            Assert.Equal(!before, GetField<bool>(cut.Instance, "_drawerOpen"));
            Assert.Equal(!before, drawer.Instance.GetState(x => x.Open));
        }
    }

    /// <summary>A disposed layout no longer listens to theme changes.</summary>
    [Fact]
    public async Task Dispose_UnsubscribesFromThemeChanges()
    {
        var cut = RenderLayout();
        Assert.Equal(1, _theme.Subscribers);

        await cut.InvokeAsync(() => cut.Instance.Dispose());

        Assert.Equal(0, _theme.Subscribers);
    }

    // ---- ThemeSelector ---------------------------------------------------------------------------------------------

    /// <summary>The theme menu lists every theme by name and marks the current one.</summary>
    [Fact]
    public async Task ThemeSelector_ListsThemes_AndMarksTheCurrentOne()
    {
        var cut = await OpenMenuAsync<ThemeSelector>();

        var items = cut.FindAll(".mud-menu-item");
        Assert.Equal(_theme.AvailableThemes.Select(t => t.Name), items.Select(i => WebUtility.HtmlDecode(i.TextContent).Trim()));
        Assert.Equal([true, false], items.Select(i => i.QuerySelector("svg") is not null));
    }

    /// <summary>Choosing a theme switches to it through the service.</summary>
    [Fact]
    public async Task ThemeSelector_SwitchesThroughTheService()
    {
        var cut = await OpenMenuAsync<ThemeSelector>();
        var nord = _theme.AvailableThemes[1];

        await ClickAsync(cut, MenuItem(cut, nord.Name));

        Assert.Equal([nord.Id], _theme.ThemeChoices);
    }

    // ---- LanguageSelector ------------------------------------------------------------------------------------------

    /// <summary>
    /// Choosing a language reloads through <c>/Culture/Set</c> with the culture and the current path and query, both
    /// escaped, so that the controller returns to the same page.
    /// </summary>
    [Theory]
    [InlineData("English", "en-US")]
    [InlineData("Deutsch", "de-DE")]
    [InlineData("Français", "fr-FR")]
    public async Task LanguageSelector_ReloadsThroughTheCultureEndpoint(string language, string culture)
    {
        Navigation.NavigateTo("/rooms?search=a%20b&page=2");
        var cut = await OpenMenuAsync<LanguageSelector>();

        await ClickAsync(cut, MenuItem(cut, language));

        var navigation = Navigation.History.First();
        Assert.Equal($"/Culture/Set?culture={culture}&redirectUri=%2Frooms%3Fsearch%3Da%20b%26page%3D2", navigation.Uri);
        Assert.True(navigation.Options.ForceLoad);
    }

    /// <summary>A recording theme service with two themes: the default theme and Nord.</summary>
    private sealed class FakeThemeService : IThemeService
    {
        private IAppTheme _current;
        private bool _isDarkMode = true;
        private Action? _changed;

        public FakeThemeService() => _current = AvailableThemes[0];

        public int Initializations { get; private set; }
        public List<string> ThemeChoices { get; } = [];
        public List<bool> DarkModeToggles { get; } = [];
        public int Subscribers => _changed?.GetInvocationList().Length ?? 0;

        public MudTheme CurrentTheme => _current.Theme;
        public string CurrentThemeId => _current.Id;
        public IReadOnlyList<IAppTheme> AvailableThemes { get; } = [new DefaultTheme(), new NordTheme()];

        public bool IsDarkMode
        {
            get => _isDarkMode;
            set => _isDarkMode = value;
        }

        public event Action? OnThemeChanged
        {
            add => _changed += value;
            remove => _changed -= value;
        }

        public Task InitializeAsync()
        {
            Initializations++;
            return Task.CompletedTask;
        }

        public Task SetThemeAsync(string themeId)
        {
            ThemeChoices.Add(themeId);
            _current = AvailableThemes.Single(t => t.Id == themeId);
            _changed?.Invoke();
            return Task.CompletedTask;
        }

        public Task ToggleDarkModeAsync(bool isDarkMode)
        {
            DarkModeToggles.Add(isDarkMode);
            _isDarkMode = isDarkMode;
            _changed?.Invoke();
            return Task.CompletedTask;
        }
    }
}
