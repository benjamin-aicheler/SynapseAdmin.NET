using SynapseAdmin.Models.ViewModels;
using SynapseAdmin.Gateways.Models.Responses;

namespace SynapseAdmin.Extensions.Mapping;

public static class RegistrationTokenMappingExtensions
{
    public static RegistrationTokenViewModel ToViewModel(this GatewayRegistrationTokenListResult.GatewayRegistrationTokenListResultToken token)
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

    public static List<RegistrationTokenViewModel> ToViewModels(this IEnumerable<GatewayRegistrationTokenListResult.GatewayRegistrationTokenListResultToken> tokens)
    {
        return tokens.Select(ToViewModel).ToList();
    }
}
