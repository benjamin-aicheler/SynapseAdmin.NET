using SynapseAdmin.Models.ViewModels;
using SynapseAdmin.Gateways.Models.Responses;

namespace SynapseAdmin.Extensions.Mapping;

public static class FederationMappingExtensions
{
    public static FederationDestinationListViewModel ToViewModel(this GatewayDestinationListResult.GatewayDestinationListResultDestination destination)
    {
        return new FederationDestinationListViewModel
        {
            Destination = destination.Destination,
            RetryLastTs = destination.RetryLastTs,
            RetryInterval = destination.RetryInterval,
            FailureTs = destination.FailureTs,
            LastSuccessfulStreamOrdering = destination.LastSuccessfulStreamOrdering
        };
    }

    public static List<FederationDestinationListViewModel> ToViewModels(this IEnumerable<GatewayDestinationListResult.GatewayDestinationListResultDestination> destinations)
    {
        return destinations.Select(ToViewModel).ToList();
    }
}
