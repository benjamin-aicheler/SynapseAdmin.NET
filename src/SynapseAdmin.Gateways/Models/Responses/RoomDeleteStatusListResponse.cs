using System.Text.Json.Serialization;

namespace SynapseAdmin.Gateways.Models.Responses;

/// <summary>
/// Answer to <c>/_synapse/admin/v2/rooms/{roomId}/delete_status</c>: the room's active deletions and those finished in the
/// last 24 hours (#518).
/// </summary>
public class RoomDeleteStatusListResponse
{
    [JsonPropertyName("results")]
    public List<RoomDeleteStatusResponse> Results { get; set; } = [];
}
