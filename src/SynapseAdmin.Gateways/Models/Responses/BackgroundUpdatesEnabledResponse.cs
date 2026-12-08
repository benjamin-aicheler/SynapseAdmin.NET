using System.Text.Json.Serialization;

namespace SynapseAdmin.Gateways.Models.Responses;

public class BackgroundUpdatesEnabledResponse
{
    [JsonPropertyName("enabled")]
    public bool Enabled { get; set; }
}
