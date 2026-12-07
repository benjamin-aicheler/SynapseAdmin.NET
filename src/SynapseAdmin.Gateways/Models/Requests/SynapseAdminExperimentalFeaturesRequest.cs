using System.Text.Json.Serialization;

namespace SynapseAdmin.Gateways.Models.Requests;

public class SynapseAdminExperimentalFeaturesRequest
{
    [JsonPropertyName("features")]
    public Dictionary<string, bool> Features { get; set; } = [];
}

