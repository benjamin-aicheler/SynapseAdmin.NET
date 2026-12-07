using System.Text.Json.Serialization;

namespace SynapseAdmin.Gateways.Models.Responses;

public class GatewayRoomStateResult
{
    [JsonPropertyName("state")]
    public List<GatewayMatrixEventResponse> Events { get; set; } = [];
}
