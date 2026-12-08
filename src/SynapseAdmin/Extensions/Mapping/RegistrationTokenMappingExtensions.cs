using SynapseAdmin.Models.ViewModels;
using SynapseAdmin.Gateways.Models.Responses;

namespace SynapseAdmin.Extensions.Mapping;

public static class RegistrationTokenMappingExtensions
{
    public static RegistrationTokenViewModel ToViewModel(this RegistrationTokenListResult.RegistrationToken token)
    {
        return new RegistrationTokenViewModel
        {
            Token = token.Token,
            UsesAllowed = token.UsesAllowed,
            Pending = token.Pending,
            Completed = token.Completed,
            ExpiryTime = token.ExpiryTime
        };
    }

    public static List<RegistrationTokenViewModel> ToViewModels(this IEnumerable<RegistrationTokenListResult.RegistrationToken> tokens)
    {
        return tokens.Select(ToViewModel).ToList();
    }
}
