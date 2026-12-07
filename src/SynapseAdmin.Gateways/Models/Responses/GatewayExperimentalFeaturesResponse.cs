using System.Text.Json.Serialization;

namespace SynapseAdmin.Gateways.Models.Responses;

public class GatewayExperimentalFeaturesResponse
{
    [JsonPropertyName("features")]
    public Dictionary<string, bool> Features { get; set; } = [];
}

