using System.Text.Json.Serialization;

namespace SynapseAdmin.Gateways.Models.Responses;

public class SynapseAdminBackgroundUpdatesEnabledResponse
{
    [JsonPropertyName("enabled")]
    public bool Enabled { get; set; }
}
