using System.Text.Json.Serialization;

namespace SynapseAdmin.Gateways.Models.Responses;

public class GatewayBackgroundUpdatesEnabledResponse
{
    [JsonPropertyName("enabled")]
    public bool Enabled { get; set; }
}
