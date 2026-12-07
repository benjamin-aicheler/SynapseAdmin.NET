using System.Text.Json;
using SynapseAdmin.Gateways.Infrastructure;
using SynapseAdmin.Gateways.Models.Responses;
using Xunit;

namespace SynapseAdmin.Gateways.Tests;

/// <summary>
/// Issue #371, the gateway's part: the user media URLs carry paging, sorting and search, and a numeric
/// <c>next_token</c> reads into the string model. The service's paging is tested in <c>UserMediaPaginationTests</c>
/// (SynapseAdmin.Tests).
/// </summary>
public class SynapseAdminGatewayUrlTests
{
    private const string UserId = "@bob:example.com";

    /// <summary>Exposes the gateway's protected JSON options and internal URL builders.</summary>
    private abstract class GatewayProbe : SynapseAdminGateway
    {
        protected GatewayProbe() : base(null!) { }
        public static JsonSerializerOptions Options => SynapseCompatibilityJsonOptions;
    }

    [Fact]
    public void NumericContinuationToken_DeserializesIntoTheStringModel()
    {
        const string json = """{"media":[{"media_id":"abc","media_length":10,"created_ts":1}],"next_token":101,"total":150}""";

        var result = JsonSerializer.Deserialize<SynapseAdminUserMediaResult>(json, GatewayProbe.Options)!;

        Assert.Equal("101", result.NextToken);
        Assert.Equal(150, result.Total);
        Assert.Single(result.Media);
    }

    [Fact]
    public void Urls_CarryPagingSortingAndSearchParameters()
    {
        Assert.Equal(
            "/_synapse/admin/v1/users/%40bob%3aexample.com/media?from=100&limit=25&order_by=created_ts&dir=b",
            SynapseAdminGateway.BuildUserMediaUrl(UserId, 100, 25, "created_ts", "b"));

        Assert.Equal(
            "/_synapse/admin/v1/statistics/users/media?limit=100&order_by=media_length&dir=b&search_term=%40bob%3aexample.com",
            SynapseAdminGateway.BuildUserMediaStatisticsUrl(100, "media_length", "b", UserId));

        Assert.Equal(
            "/_synapse/admin/v1/statistics/users/media?limit=10&order_by=media_length&dir=b",
            SynapseAdminGateway.BuildUserMediaStatisticsUrl(10, "media_length", "b", null));
    }
}
