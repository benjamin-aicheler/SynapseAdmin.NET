using System.Text.Json.Serialization;

namespace SynapseAdmin.Gateways.Models.Responses;

public class GatewayRoomStatisticsResponse
{
    [JsonPropertyName("rooms")]
    public List<RoomStatistic> Rooms { get; set; } = [];

    public class RoomStatistic
    {
        [JsonPropertyName("room_id")]
        public string RoomId { get; set; } = string.Empty;

        [JsonPropertyName("estimated_size")]
        public long EstimatedSize { get; set; }
    }
}
