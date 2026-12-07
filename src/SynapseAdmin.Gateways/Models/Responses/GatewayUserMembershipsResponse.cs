using System.Text.Json.Serialization;

namespace SynapseAdmin.Gateways.Models.Responses;

public class GatewayUserMembershipsResponse
{
    [JsonPropertyName("memberships")]
    public Dictionary<string, string> Memberships { get; set; } = [];
}
