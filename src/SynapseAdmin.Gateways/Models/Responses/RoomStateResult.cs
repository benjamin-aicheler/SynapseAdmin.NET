using System.Text.Json.Serialization;

namespace SynapseAdmin.Gateways.Models.Responses;

public class RoomStateResult
{
    [JsonPropertyName("state")]
    public List<StateEventResponse> Events { get; set; } = [];
}
