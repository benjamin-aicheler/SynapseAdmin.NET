using System.Text.Json.Serialization;

namespace SynapseAdmin.Gateways.Models.Responses;

public class SynapseVersionResponse
{
    [JsonPropertyName("server_version")]
    public string ServerVersion { get; set; } = string.Empty;
}
