using System.Net;
using LibMatrix;
using Microsoft.AspNetCore.Http;
using SynapseAdmin.Gateways.Infrastructure;
using Xunit;

namespace SynapseAdmin.Gateways.Tests;

/// <summary>
/// The reads no other test sent (#691): a user's memberships and experimental features, a room's members and media, the
/// largest rooms, a purge's status, the registration tokens, the server version, the background updates' status and
/// fetching an event. For each: the exact GET target (IDs encoded), the answer the reference shows parsed into the
/// response, its cancellation token and the same error behavior as the other calls. Also when fetching an event means
/// "no such event" (<c>null</c>) and when it still throws.
/// </summary>
public sealed partial class SynapseAdminGatewayCharacterizationTests
{
    /// <summary>
    /// One read with fixed arguments: the target it must request, the answer the server gives (shaped like the reference's
    /// example) and the parsed result, compared with <see cref="Assert.Equivalent"/>.
    /// </summary>
    private sealed record ReadCase(string Target, Func<IResult> Response, Func<SynapseAdminGateway, CancellationToken, Task<object?>> Call, object Expected);

    private static readonly Dictionary<string, ReadCase> ReadCases = new()
    {
        ["UserMemberships"] = new(
            "/_synapse/admin/v1/users/%40alice%3aexample.com/memberships",
            () => Results.Json(new { memberships = new Dictionary<string, string> { ["!a:example.com"] = "join", ["!b:example.com"] = "leave" } }),
            async (g, ct) => await g.GetUserMembershipsAsync("@alice:example.com", ct),
            new { Memberships = new Dictionary<string, string> { ["!a:example.com"] = "join", ["!b:example.com"] = "leave" } }),
        ["UserExperimentalFeatures"] = new(
            "/_synapse/admin/v1/experimental_features/%40alice%3aexample.com",
            () => Results.Json(new { features = new Dictionary<string, bool> { ["msc3026"] = true, ["msc3881"] = false } }),
            async (g, ct) => await g.GetUserExperimentalFeaturesAsync("@alice:example.com", ct),
            new { Features = new Dictionary<string, bool> { ["msc3026"] = true, ["msc3881"] = false } }),
        ["RoomMembers"] = new(
            "/_synapse/admin/v1/rooms/!room%3aexample.com/members",
            () => Results.Json(new { members = new[] { "@foo:example.com", "@bar:example.com" }, total = 2 }),
            async (g, ct) => await g.GetRoomMembersAsync("!room:example.com", ct),
            new { Members = new[] { "@foo:example.com", "@bar:example.com" }, Total = 2 }),
        ["RoomMediaList"] = new(
            "/_synapse/admin/v1/room/!room%3aexample.com/media",
            () => Results.Json(new { local = new[] { "mxc://example.com/a" }, remote = new[] { "mxc://remote.example/b" } }),
            async (g, ct) => await g.GetRoomMediaListAsync("!room:example.com", ct),
            new { Local = new[] { "mxc://example.com/a" }, Remote = new[] { "mxc://remote.example/b" } }),
        // estimated_size is in bytes and exceeds an int (the reference's example is 47325417353).
        ["LargestRooms"] = new(
            "/_synapse/admin/v1/statistics/database/rooms",
            () => Results.Json(new { rooms = new[] { new { room_id = "!big:example.com", estimated_size = 47325417353L } } }),
            async (g, ct) => await g.GetLargestRoomsAsync(ct),
            new { Rooms = new[] { new { RoomId = "!big:example.com", EstimatedSize = 47325417353L } } }),
        ["PurgeHistoryStatus"] = new(
            "/_synapse/admin/v1/purge_history_status/purge%2f1",
            () => Results.Json(new { status = "failed", error = "Something broke" }),
            async (g, ct) => await g.GetPurgeHistoryStatusAsync("purge/1", ct),
            new { Status = "failed", Error = "Something broke" }),
        // No valid filter: every token, whatever its validity. uses_allowed and expiry_time may be null.
        ["RegistrationTokens"] = new(
            "/_synapse/admin/v1/registration_tokens",
            () => Results.Json(new
            {
                registration_tokens = new object[]
                {
                    new { token = "abcd", uses_allowed = 3, pending = 0, completed = 1, expiry_time = (long?)null },
                    new { token = "wxyz", uses_allowed = (int?)null, pending = 1, completed = 9, expiry_time = 1625394937000L },
                }
            }),
            async (g, ct) => await g.GetRegistrationTokensAsync(ct),
            new[]
            {
                new { Token = "abcd", UsesAllowed = (int?)3, Pending = 0, Completed = 1, ExpiryTime = (long?)null },
                new { Token = "wxyz", UsesAllowed = (int?)null, Pending = 1, Completed = 9, ExpiryTime = (long?)1625394937000L },
            }),
        ["SynapseVersion"] = new(
            "/_synapse/admin/v1/server_version",
            () => Results.Json(new { server_version = "1.165.0 (b=develop, abcdef123)" }),
            async (g, ct) => await g.GetSynapseVersionAsync(ct),
            new { ServerVersion = "1.165.0 (b=develop, abcdef123)" }),
        // The durations and speeds are JSON numbers, as Synapse sends them (#691).
        ["BackgroundUpdatesStatus"] = new(
            "/_synapse/admin/v1/background_updates/status",
            () => Results.Json(new
            {
                enabled = true,
                current_updates = new Dictionary<string, object>
                {
                    ["master"] = new { name = "populate_stats_process_rooms", total_item_count = 50, total_duration_ms = 10000.0, average_items_per_ms = 2.2 }
                }
            }),
            async (g, ct) => await g.GetBackgroundUpdatesStatusAsync(ct),
            new
            {
                Enabled = true,
                CurrentUpdates = new Dictionary<string, object>
                {
                    ["master"] = new { Name = "populate_stats_process_rooms", TotalItemCount = 50L, TotalDurationMs = 10000.0, AverageItemsPerMs = 2.2 }
                }
            }),
        // The event's JSON is kept as it is; the test reads two fields of it.
        ["FetchEvent"] = new(
            "/_synapse/admin/v1/fetch_event/%24event%3aexample.com",
            () => Results.Json(new { @event = new { event_id = "$event:example.com", type = "m.room.message", content = new { body = "Hey now" } } }),
            async (g, ct) => (await g.FetchEventAsync("$event:example.com", ct)) is { Event: { } e }
                ? new { EventId = (string?)e["event_id"], Body = (string?)e["content"]?["body"] }
                : null,
            new { EventId = "$event:example.com", Body = "Hey now" }),
    };

    public static TheoryData<string> ReadCaseNames => new(ReadCases.Keys);

    // The server accepts only GET and answers any other method with 405 M_UNRECOGNIZED, as Synapse does.
    [Theory]
    [MemberData(nameof(ReadCaseNames))]
    public async Task Read_SendsTheDocumentedRequest_AndParsesTheAnswer(string name)
    {
        var read = ReadCases[name];
        _homeserver.AllowedMethod = "GET";
        _homeserver.Respond = read.Response;

        var result = await read.Call(_gateway, CancellationToken.None);

        var request = Assert.Single(_homeserver.Requests);
        Assert.Equal(("GET", read.Target), (request.Method, request.Target));
        Assert.Equivalent(read.Expected, result, strict: true);
    }

    [Theory]
    [MemberData(nameof(ReadCaseNames))]
    public async Task Read_CancelledToken_SendsNoRequest(string name)
    {
        var read = ReadCases[name];
        _homeserver.Respond = read.Response;
        using var cts = new CancellationTokenSource();
        await cts.CancelAsync();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => read.Call(_gateway, cts.Token));

        Assert.Empty(_homeserver.Requests);
    }

    [Theory]
    [MemberData(nameof(ReadCaseNames))]
    public async Task Read_MatrixErrorResponse_ThrowsMatrixException(string name)
    {
        _homeserver.Respond = () => Results.Json(new { errcode = "M_FORBIDDEN", error = "You are not a server admin" }, statusCode: 403);

        var ex = await Assert.ThrowsAsync<MatrixException>(() => ReadCases[name].Call(_gateway, CancellationToken.None));

        Assert.Equal("M_FORBIDDEN", ex.ErrorCode);
    }

    [Theory]
    [MemberData(nameof(ReadCaseNames))]
    public async Task Read_NonJsonErrorResponse_ThrowsHttpRequestException(string name)
    {
        _homeserver.Respond = () => Results.Text("Internal Server Error", statusCode: 500);

        var ex = await Assert.ThrowsAsync<HttpRequestException>(() => ReadCases[name].Call(_gateway, CancellationToken.None));

        Assert.Equal(HttpStatusCode.InternalServerError, ex.StatusCode);
    }

    /// <summary>An answer without the list is no tokens rather than <c>null</c>.</summary>
    [Fact]
    public async Task GetRegistrationTokens_WithoutAList_ReturnsNoTokens()
    {
        _homeserver.Respond = () => Results.Json(new { });

        Assert.Empty(await _gateway.GetRegistrationTokensAsync());
    }

    /// <summary>
    /// Synapse answers an unknown event with <c>404 M_NOT_FOUND</c>; a bare <c>404</c> means the same. Both are "no such
    /// event", which the forensics page shows as not found.
    /// </summary>
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task FetchEvent_NotFound_ReturnsNull(bool matrixError)
    {
        _homeserver.Respond = () => matrixError
            ? Results.Json(new { errcode = "M_NOT_FOUND", error = "Event not found" }, statusCode: 404)
            : Results.Text("Not Found", statusCode: 404);

        Assert.Null(await _gateway.FetchEventAsync("$missing:example.com"));
    }

    /// <summary>
    /// Any other error still throws, so it is reported as a failure instead of "not found": a server without the endpoint
    /// (<c>404 M_UNRECOGNIZED</c>), a refusal, or a server error.
    /// </summary>
    [Theory]
    [InlineData(404, "M_UNRECOGNIZED")]
    [InlineData(403, "M_FORBIDDEN")]
    [InlineData(400, "M_INVALID_PARAM")]
    public async Task FetchEvent_OtherMatrixError_Throws(int statusCode, string errcode)
    {
        _homeserver.Respond = () => Results.Json(new { errcode, error = "Nope" }, statusCode: statusCode);

        var ex = await Assert.ThrowsAsync<MatrixException>(() => _gateway.FetchEventAsync("$event:example.com"));

        Assert.Equal(errcode, ex.ErrorCode);
    }
}
