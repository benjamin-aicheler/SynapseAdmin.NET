using System.Text.Json.Serialization;

namespace SynapseAdmin.Gateways.Models.Responses;

public class RoomMediaListResponse
{
    [JsonPropertyName("local")]
    public List<string> Local { get; set; } = [];

    [JsonPropertyName("remote")]
    public List<string> Remote { get; set; } = [];
}
