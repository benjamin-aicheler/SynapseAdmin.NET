using System.Text.Json.Serialization;

namespace SynapseAdmin.Gateways.Models.Responses;

public class GatewayVersionResponse
{
    [JsonPropertyName("server_version")]
    public string ServerVersion { get; set; } = string.Empty;
}
