using System.ComponentModel.DataAnnotations;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;
using SynapseAdmin.Models.ViewModels;
using SynapseAdmin.Resources;
using SynapseAdmin.Tests.TestSupport;
using Xunit;

namespace SynapseAdmin.Tests;

/// <summary>
/// <see cref="LoginViewModel"/>'s validation (#694): which fields each login method requires, the member each error
/// names, and that the messages come from the localizer in the validation context's services.
/// </summary>
public sealed class LoginViewModelTests
{
    [Fact]
    public void Defaults_ArePasswordLoginOnMatrixOrg()
    {
        var model = new LoginViewModel();

        Assert.Equal(LoginMethod.Password, model.Method);
        Assert.Equal("https://matrix.org", model.Homeserver);
        Assert.Equal(("", "", ""), (model.Username, model.Password, model.AccessToken));
    }

    public static TheoryData<LoginMethod, string, string, string, string, (string Key, string Member)[]> Cases => new()
    {
        // Complete input for each method: no error.
        { LoginMethod.Password, "https://hs", "alice", "secret", "", [] },
        { LoginMethod.AccessToken, "https://hs", "", "", "syt_token", [] },
        // The homeserver is required for both methods; whitespace counts as empty.
        { LoginMethod.Password, " ", "alice", "secret", "", [("HomeserverUrlRequired", "Homeserver")] },
        { LoginMethod.AccessToken, "", "", "", "syt_token", [("HomeserverUrlRequired", "Homeserver")] },
        // The password method requires a username and a password, not a token.
        { LoginMethod.Password, "https://hs", "", "secret", "", [("UsernameRequired", "Username")] },
        { LoginMethod.Password, "https://hs", "alice", "\t", "", [("PasswordRequired", "Password")] },
        { LoginMethod.Password, "", "", "", "", [("HomeserverUrlRequired", "Homeserver"), ("UsernameRequired", "Username"), ("PasswordRequired", "Password")] },
        // The token method requires a token, not a username or a password.
        { LoginMethod.AccessToken, "https://hs", "", "", " ", [("AccessTokenRequired", "AccessToken")] },
        { LoginMethod.AccessToken, "", "", "", "", [("HomeserverUrlRequired", "Homeserver"), ("AccessTokenRequired", "AccessToken")] },
    };

    /// <summary>Each missing field gives one error, named for its member, with the localizer's message.</summary>
    [Theory]
    [MemberData(nameof(Cases))]
    public void Validate_RequiresTheFieldsOfTheChosenMethod(
        LoginMethod method, string homeserver, string username, string password, string token, (string Key, string Member)[] expected)
    {
        var model = new LoginViewModel { Method = method, Homeserver = homeserver, Username = username, Password = password, AccessToken = token };
        var services = new ServiceCollection().AddSingleton<IStringLocalizer<SharedResources>>(new KeyLocalizer()).BuildServiceProvider();

        var errors = Validate(model, services);

        Assert.Equal(expected, errors.Select(e => (e.ErrorMessage!, Assert.Single(e.MemberNames))));
    }

    /// <summary>Without a localizer in the services, the messages are the English fallbacks.</summary>
    [Fact]
    public void Validate_WithoutLocalizer_UsesEnglishFallbacks()
    {
        var password = new LoginViewModel { Homeserver = "" };
        var token = new LoginViewModel { Method = LoginMethod.AccessToken };

        Assert.Equal(
            ["Homeserver URL is required!", "Username is required!", "Password is required!"],
            Validate(password, null).Select(e => e.ErrorMessage));
        Assert.Equal(["Access token is required!"], Validate(token, null).Select(e => e.ErrorMessage));
    }

    private static List<ValidationResult> Validate(LoginViewModel model, IServiceProvider? services)
    {
        var results = new List<ValidationResult>();
        Validator.TryValidateObject(model, new ValidationContext(model, services, null), results, validateAllProperties: true);
        return results;
    }
}
