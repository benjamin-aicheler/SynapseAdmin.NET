using System.Text.Json.Serialization;

namespace SynapseAdmin.Gateways.Models.Responses;

public class SynapseAdminPurgeMediaCacheResponse
{
    [JsonPropertyName("deleted")]
    public int Deleted { get; set; }
}
