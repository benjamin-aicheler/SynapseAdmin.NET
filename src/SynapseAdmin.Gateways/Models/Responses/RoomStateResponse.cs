using System.Text.Json.Serialization;

namespace SynapseAdmin.Gateways.Models.Responses;

public class RoomStateResponse
{
    [JsonPropertyName("state")]
    public List<StateEventResponse> Events { get; set; } = [];
}
