using System.Text.Json.Serialization;

namespace SynapseAdmin.Gateways.Models.Responses;

public class DeleteMediaResponse
{
    [JsonPropertyName("deleted_media")]
    public List<string> DeletedMedia { get; set; } = [];

    [JsonPropertyName("total")]
    public int Total { get; set; }
}
