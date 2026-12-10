using System.Net;
using LibMatrix;
using Microsoft.AspNetCore.Http;
using SynapseAdmin.Gateways.Infrastructure;
using SynapseAdmin.Gateways.Models.Requests;
using Xunit;

namespace SynapseAdmin.Gateways.Tests;

/// <summary>
/// The write operations no other test sent (#688): deactivating a user, purging room history, purging the remote media
/// cache, sending a server notice, enabling background updates and starting a job, renewing account validity, and setting
/// a user's experimental features. For each: the exact request as the Synapse Admin API reference documents it (method,
/// target, Content-Type, body with the optional fields left out when unset), against a server that accepts only that
/// method, the response field it reads, its cancellation token and the same error behavior as the other calls.
/// </summary>
public sealed partial class SynapseAdminGatewayCharacterizationTests
{
    private const string WriteUserTarget = "%40alice%3aexample.com";

    /// <summary>
    /// One write call with fixed arguments: the request it must send, the answer the server gives (shaped like Synapse's)
    /// and the value the call returns from it (<c>null</c> for calls that read no response).
    /// </summary>
    private sealed record WriteCase(
        CapturedRequest Request,
        Func<IResult> Response,
        Func<SynapseAdminGateway, CancellationToken, Task<object?>> Call,
        object? Expected);

    private static CapturedRequest Json(string method, string target, string body) =>
        new(method, target, "application/json; charset=utf-8", body);

    private static readonly Dictionary<string, WriteCase> WriteCases = new()
    {
        // POST /_synapse/admin/v1/deactivate/<user_id> with {"erase": …}; the answer isn't read.
        ["Deactivate"] = new(
            Json("POST", $"/_synapse/admin/v1/deactivate/{WriteUserTarget}", """{"erase":false}"""),
            () => Results.Json(new { id_server_unbind_result = "success" }),
            async (g, ct) => { await g.DeactivateUserAsync("@alice:example.com", false, ct); return null; },
            null),
        ["DeactivateAndErase"] = new(
            Json("POST", $"/_synapse/admin/v1/deactivate/{WriteUserTarget}", """{"erase":true}"""),
            () => Results.Json(new { id_server_unbind_result = "success" }),
            async (g, ct) => { await g.DeactivateUserAsync("@alice:example.com", true, ct); return null; },
            null),

        // POST /_synapse/admin/v1/purge_history/<room_id> with delete_local_events and one of purge_up_to_ts or
        // purge_up_to_event_id; the other is left out. Synapse answers {"purge_id": …}.
        ["PurgeHistoryUpToTimestamp"] = new(
            Json("POST", "/_synapse/admin/v1/purge_history/!room%3aexample.com",
                """{"delete_local_events":true,"purge_up_to_ts":1700000000000}"""),
            () => Results.Json(new { purge_id = "purge-1" }),
            async (g, ct) => (await g.PurgeRoomHistoryAsync("!room:example.com",
                new PurgeHistoryRequest { DeleteLocalEvents = true, PurgeUpToTs = 1700000000000 }, ct))?.PurgeId,
            "purge-1"),
        ["PurgeHistoryUpToEvent"] = new(
            Json("POST", "/_synapse/admin/v1/purge_history/!room%3aexample.com",
                """{"delete_local_events":false,"purge_up_to_event_id":"$event:example.com"}"""),
            () => Results.Json(new { purge_id = "purge-2" }),
            async (g, ct) => (await g.PurgeRoomHistoryAsync("!room:example.com",
                new PurgeHistoryRequest { DeleteLocalEvents = false, PurgeUpToEventId = "$event:example.com" }, ct))?.PurgeId,
            "purge-2"),

        // POST /_synapse/admin/v1/purge_media_cache?before_ts=<ms> with {}. Synapse answers {"deleted": …}.
        ["PurgeRemoteMediaCache"] = new(
            Json("POST", "/_synapse/admin/v1/purge_media_cache?before_ts=1700000000000", "{}"),
            () => Results.Json(new { deleted = 10 }),
            async (g, ct) => (await g.PurgeRemoteMediaCacheAsync(1700000000000, ct))?.Deleted,
            10),

        // POST /_synapse/admin/v1/send_server_notice with user_id and content; type and state_key only when given.
        // The content is an object of any shape, so its own fields must reach the body. Synapse answers {"event_id": …}.
        ["SendServerNotice"] = new(
            Json("POST", "/_synapse/admin/v1/send_server_notice",
                """{"user_id":"@alice:example.com","content":{"msgtype":"m.text","body":"Maintenance tonight"}}"""),
            () => Results.Json(new { event_id = "$notice:example.com" }),
            async (g, ct) => (await g.SendServerNoticeAsync("@alice:example.com",
                new { msgtype = "m.text", body = "Maintenance tonight" }, cancellationToken: ct))?.EventId,
            "$notice:example.com"),
        ["SendServerNoticeAsStateEvent"] = new(
            Json("POST", "/_synapse/admin/v1/send_server_notice",
                """{"user_id":"@alice:example.com","content":{"topic":"Notices"},"type":"m.room.topic","state_key":""}"""),
            () => Results.Json(new { event_id = "$topic:example.com" }),
            async (g, ct) => (await g.SendServerNoticeAsync("@alice:example.com",
                new { topic = "Notices" }, "m.room.topic", "", ct))?.EventId,
            "$topic:example.com"),

        // POST /_synapse/admin/v1/background_updates/enabled with {"enabled": …}. Synapse answers with the same field.
        ["EnableBackgroundUpdates"] = new(
            Json("POST", "/_synapse/admin/v1/background_updates/enabled", """{"enabled":true}"""),
            () => Results.Json(new { enabled = true }),
            async (g, ct) => (await g.SetBackgroundUpdatesEnabledAsync(true, ct))?.Enabled,
            true),
        ["DisableBackgroundUpdates"] = new(
            Json("POST", "/_synapse/admin/v1/background_updates/enabled", """{"enabled":false}"""),
            () => Results.Json(new { enabled = false }),
            async (g, ct) => (await g.SetBackgroundUpdatesEnabledAsync(false, ct))?.Enabled,
            false),

        // POST /_synapse/admin/v1/background_updates/start_job with {"job_name": …}; the answer isn't read.
        ["StartBackgroundUpdatesJob"] = new(
            Json("POST", "/_synapse/admin/v1/background_updates/start_job", """{"job_name":"populate_stats_process_rooms"}"""),
            () => Results.Json(new { }),
            async (g, ct) => { await g.StartBackgroundUpdatesJobAsync("populate_stats_process_rooms", ct); return null; },
            null),

        // POST /_synapse/admin/v1/account_validity/validity with user_id; expiration_ts and enable_renewal_emails only
        // when given. Synapse answers {"expiration_ts": …}.
        ["RenewAccountValidity"] = new(
            Json("POST", "/_synapse/admin/v1/account_validity/validity", """{"user_id":"@alice:example.com"}"""),
            () => Results.Json(new { expiration_ts = 1800000000000 }),
            async (g, ct) => (await g.RenewAccountValidityAsync(new AccountValidityRequest { UserId = "@alice:example.com" }, ct))?.ExpirationTs,
            1800000000000L),
        ["RenewAccountValidityWithAllFields"] = new(
            Json("POST", "/_synapse/admin/v1/account_validity/validity",
                """{"user_id":"@alice:example.com","expiration_ts":1700000000000,"enable_renewal_emails":false}"""),
            () => Results.Json(new { expiration_ts = 1700000000000 }),
            async (g, ct) => (await g.RenewAccountValidityAsync(new AccountValidityRequest
            {
                UserId = "@alice:example.com",
                ExpirationTs = 1700000000000,
                EnableRenewalEmails = false
            }, ct))?.ExpirationTs,
            1700000000000L),

        // PUT /_synapse/admin/v1/experimental_features/<user_id> with {"features": {…}}; the answer isn't read.
        ["SetUserExperimentalFeatures"] = new(
            Json("PUT", $"/_synapse/admin/v1/experimental_features/{WriteUserTarget}", """{"features":{"msc3026":true,"msc3881":false}}"""),
            () => Results.Json(new { }),
            async (g, ct) =>
            {
                await g.SetUserExperimentalFeaturesAsync("@alice:example.com",
                    new ExperimentalFeaturesRequest { Features = new() { ["msc3026"] = true, ["msc3881"] = false } }, ct);
                return null;
            },
            null),
    };

    public static TheoryData<string> WriteCaseNames => new(WriteCases.Keys);

    // The server accepts only the documented method and answers any other with 405 M_UNRECOGNIZED, as Synapse does
    // (#516, #517), so a wrong method fails the call instead of passing unnoticed.
    [Theory]
    [MemberData(nameof(WriteCaseNames))]
    public async Task Write_SendsTheDocumentedRequest_AndReadsTheAnswer(string name)
    {
        var write = WriteCases[name];
        _homeserver.AllowedMethod = write.Request.Method;
        _homeserver.Respond = write.Response;

        var result = await write.Call(_gateway, CancellationToken.None);

        Assert.Equal(write.Request, Assert.Single(_homeserver.Requests));
        Assert.Equal(write.Expected, result);
    }

    [Theory]
    [MemberData(nameof(WriteCaseNames))]
    public async Task Write_CancelledToken_SendsNoRequest(string name)
    {
        var write = WriteCases[name];
        _homeserver.Respond = write.Response;
        using var cts = new CancellationTokenSource();
        await cts.CancelAsync();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => write.Call(_gateway, cts.Token));

        Assert.Empty(_homeserver.Requests);
    }

    [Theory]
    [MemberData(nameof(WriteCaseNames))]
    public async Task Write_MatrixErrorResponse_ThrowsMatrixException(string name)
    {
        _homeserver.Respond = () => Results.Json(new { errcode = "M_FORBIDDEN", error = "You are not a server admin" }, statusCode: 403);

        var ex = await Assert.ThrowsAsync<MatrixException>(() => WriteCases[name].Call(_gateway, CancellationToken.None));

        Assert.Equal("M_FORBIDDEN", ex.ErrorCode);
    }

    [Theory]
    [MemberData(nameof(WriteCaseNames))]
    public async Task Write_NonJsonErrorResponse_ThrowsHttpRequestException(string name)
    {
        _homeserver.Respond = () => Results.Text("Internal Server Error", statusCode: 500);

        var ex = await Assert.ThrowsAsync<HttpRequestException>(() => WriteCases[name].Call(_gateway, CancellationToken.None));

        Assert.Equal(HttpStatusCode.InternalServerError, ex.StatusCode);
    }
}
