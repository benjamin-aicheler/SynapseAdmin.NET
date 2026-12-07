using System.Text.Json.Serialization;

namespace SynapseAdmin.Gateways.Models.Responses;

public class GatewayRoomListResult
{
    [JsonPropertyName("offset")]
    public int Offset { get; set; }

    [JsonPropertyName("total_rooms")]
    public int TotalRooms { get; set; }

    [JsonPropertyName("next_batch")]
    public int? NextBatch { get; set; }

    [JsonPropertyName("prev_batch")]
    public int? PrevBatch { get; set; }

    [JsonPropertyName("rooms")]
    public List<GatewayRoomListResultRoom> Rooms { get; set; } = [];

    public class GatewayRoomListResultRoom
    {
        [JsonPropertyName("room_id")]
        public string RoomId { get; set; } = null!;

        [JsonPropertyName("name")]
        public string? Name { get; set; }

        [JsonPropertyName("canonical_alias")]
        public string? CanonicalAlias { get; set; }

        [JsonPropertyName("joined_members")]
        public int JoinedMembers { get; set; }

        [JsonPropertyName("joined_local_members")]
        public int JoinedLocalMembers { get; set; }

        [JsonPropertyName("version")]
        public string? Version { get; set; }

        [JsonPropertyName("creator")]
        public string? Creator { get; set; }

        [JsonPropertyName("encryption")]
        public string? Encryption { get; set; }

        [JsonPropertyName("federatable")]
        public bool Federatable { get; set; }

        [JsonPropertyName("public")]
        public bool Public { get; set; }

        [JsonPropertyName("join_rules")]
        public string? JoinRules { get; set; }

        [JsonPropertyName("guest_access")]
        public string? GuestAccess { get; set; }

        [JsonPropertyName("history_visibility")]
        public string? HistoryVisibility { get; set; }

        [JsonPropertyName("state_events")]
        public int StateEvents { get; set; }

        [JsonPropertyName("avatar")]
        public string? AvatarUrl { get; set; }

        [JsonPropertyName("room_type")]
        public string? RoomType { get; set; }

        [JsonPropertyName("forgotten")]
        public bool? Forgotten { get; set; }

        [JsonPropertyName("tombstoned")]
        public bool? Tombstoned { get; set; }

        [JsonPropertyName("replacement_room")]
        public string? ReplacementRoom { get; set; }

        [JsonPropertyName("gay.rory.synapse_admin_extensions.tombstone")]
        public GatewayMatrixEventResponse? TombstoneEvent { get; set; }

        [JsonPropertyName("gay.rory.synapse_admin_extensions.create")]
        public GatewayMatrixEventResponse? CreateEvent { get; set; }

        [JsonPropertyName("gay.rory.synapse_admin_extensions.topic")]
        public GatewayMatrixEventResponse? TopicEvent { get; set; }
    }
}
