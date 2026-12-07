using System.Text.Json.Serialization;

namespace SynapseAdmin.Gateways.Models.Responses;

public class GatewayPurgeMediaCacheResponse
{
    [JsonPropertyName("deleted")]
    public int Deleted { get; set; }
}
