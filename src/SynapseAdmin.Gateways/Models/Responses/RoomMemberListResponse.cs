using System.Text.Json.Serialization;

namespace SynapseAdmin.Gateways.Models.Responses;

public class RoomMemberListResponse
{
    [JsonPropertyName("members")]
    public List<string> Members { get; set; } = [];

    [JsonPropertyName("total")]
    public int Total { get; set; }
}
