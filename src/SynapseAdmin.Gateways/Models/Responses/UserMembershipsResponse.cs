using System.Text.Json.Serialization;

namespace SynapseAdmin.Gateways.Models.Responses;

public class UserMembershipsResponse
{
    [JsonPropertyName("memberships")]
    public Dictionary<string, string> Memberships { get; set; } = [];
}
