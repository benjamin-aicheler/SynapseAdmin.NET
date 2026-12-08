using System.Text.Json.Serialization;

namespace SynapseAdmin.Gateways.Models.Responses;

public class ExperimentalFeaturesResponse
{
    [JsonPropertyName("features")]
    public Dictionary<string, bool> Features { get; set; } = [];
}

