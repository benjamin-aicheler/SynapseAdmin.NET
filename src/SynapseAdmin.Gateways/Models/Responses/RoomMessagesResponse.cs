using System.Text.Json;
using System.Text.Json.Serialization;

namespace SynapseAdmin.Gateways.Models.Responses;

public class RoomMessagesResponse
{
    [JsonPropertyName("chunk")]
    public List<Event> Chunk { get; set; } = [];

    [JsonPropertyName("start")]
    public string? Start { get; set; }

    [JsonPropertyName("end")]
    public string? End { get; set; }

    [JsonPropertyName("state")]
    public List<Event> State { get; set; } = [];
}

public class Event
{
    [JsonPropertyName("event_id")]
    public string EventId { get; set; } = string.Empty;

    [JsonPropertyName("sender")]
    public string Sender { get; set; } = string.Empty;

    [JsonPropertyName("origin_server_ts")]
    public long OriginServerTs { get; set; }

    [JsonPropertyName("type")]
    public string Type { get; set; } = string.Empty;

    [JsonPropertyName("state_key")]
    public string? StateKey { get; set; }

    [JsonPropertyName("content")]
    public JsonElement? Content { get; set; }

    [JsonPropertyName("unsigned")]
    public JsonElement? Unsigned { get; set; }
}
