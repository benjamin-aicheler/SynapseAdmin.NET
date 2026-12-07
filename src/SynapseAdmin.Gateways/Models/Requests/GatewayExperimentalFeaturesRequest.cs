using System.Text.Json.Serialization;

namespace SynapseAdmin.Gateways.Models.Requests;

public class GatewayExperimentalFeaturesRequest
{
    [JsonPropertyName("features")]
    public Dictionary<string, bool> Features { get; set; } = [];
}

