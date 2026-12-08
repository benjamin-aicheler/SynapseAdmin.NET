using System.Text.Json.Serialization;

namespace SynapseAdmin.Gateways.Models.Responses;

public class PurgeHistoryResponse
{
    [JsonPropertyName("purge_id")]
    public string PurgeId { get; set; } = string.Empty;
}
