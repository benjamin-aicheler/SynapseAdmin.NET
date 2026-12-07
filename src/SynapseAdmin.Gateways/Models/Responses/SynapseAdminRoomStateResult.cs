using System.Text.Json.Serialization;

namespace SynapseAdmin.Gateways.Models.Responses;

public class SynapseAdminRoomStateResult
{
    [JsonPropertyName("state")]
    public List<MatrixEventResponse> Events { get; set; } = [];
}
