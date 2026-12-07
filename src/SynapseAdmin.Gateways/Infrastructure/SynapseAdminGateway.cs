using LibMatrix.Homeservers;
using LibMatrix.StructuredData;
using SynapseAdmin.Gateways.Models.Responses;
using SynapseAdmin.Gateways.Models.Requests;
using System.Text;
using System.Text.Json;
using ArcaneLibs.Extensions;
using SynapseAdmin.Gateways.Infrastructure.Serialization;

namespace SynapseAdmin.Gateways.Infrastructure;

/// <summary>
/// The Synapse Admin API contract (ADR 0006): every request follows the Synapse Admin API reference. Serves Synapse and
/// any homeserver that answers the admin API without a gateway class of its own. A server that deviates gets a subclass
/// that overrides the deviating methods, such as <see cref="TuwunelAdminGateway"/>. <c>serverBrand</c> is
/// only reported, never used for a decision.
/// Does not depend on LibMatrix's SDK-level .Admin properties, so it also works on homeservers that return
/// AuthenticatedHomeserverGeneric instead of AuthenticatedHomeserverSynapse.
/// </summary>
internal class SynapseAdminGateway(
    AuthenticatedHomeserverGeneric homeserver,
    string serverBrand = GatewayConstants.SynapseBrand,
    string serverVersion = GatewayConstants.UnknownVersion) : MatrixGatewayBase(homeserver)
{
    public override bool SupportsAdminApi => true;
    public override string ServerBrand => serverBrand;
    public override string ServerVersion => serverVersion;

    /// <summary>
    /// Cached options to handle Synapse's inconsistent next_token types (String vs Number).
    /// Passed only to JsonSerializer.DeserializeAsync (never to LibMatrix's mutating MatrixHttpClient).
    /// </summary>
    protected static readonly JsonSerializerOptions SynapseCompatibilityJsonOptions = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringConverter() }
    };

    /// <summary>
    /// GET and deserialize with <see cref="SynapseCompatibilityJsonOptions"/>. Never switch this to GetFromJsonAsync:
    /// LibMatrix's MatrixHttpClient mutates the options it is given.
    /// </summary>
    private async Task<T?> GetWithCompatibilityOptionsAsync<T>(string url, CancellationToken cancellationToken)
    {
        using var response = await Homeserver.ClientHttpClient.GetAsync(url, cancellationToken);
        response.EnsureSuccessStatusCode();
        await using var contentStream = await response.Content.ReadAsStreamAsync(cancellationToken);
        return await JsonSerializer.DeserializeAsync<T>(contentStream, SynapseCompatibilityJsonOptions, cancellationToken);
    }

    /// <summary>
    /// GET a status that may not exist: <c>null</c> for a 404 (<c>M_NOT_FOUND</c> or a bare 404 from a proxy) and for
    /// <c>M_UNRECOGNIZED</c> (a homeserver without the endpoint, as 404 or 405). Every other error propagates.
    /// </summary>
    private async Task<T?> GetOptionalStatusAsync<T>(string url, CancellationToken cancellationToken) where T : class
    {
        try
        {
            return await Homeserver.ClientHttpClient.GetFromJsonAsync<T>(url, cancellationToken: cancellationToken);
        }
        catch (HttpRequestException ex) when (ex.StatusCode == System.Net.HttpStatusCode.NotFound)
        {
            return null;
        }
        catch (LibMatrix.MatrixException ex) when (ex.ErrorCode is "M_NOT_FOUND" or "M_UNRECOGNIZED")
        {
            return null;
        }
    }

    /// <summary>POST an empty JSON object (<c>{}</c>) to an endpoint whose response body is not read.</summary>
    private async Task PostEmptyAsync(string url, CancellationToken cancellationToken)
    {
        using var resp = await Homeserver.ClientHttpClient.PostAsJsonAsync(url, new { }, cancellationToken: cancellationToken);
        resp.EnsureSuccessStatusCode();
    }

    // --- User Management ---

    public override async Task<SynapseAdminUserListResult?> GetUserListAsync(int offset, int limit, string orderBy, string direction, string? searchTerm = null, CancellationToken cancellationToken = default)
    {
        // locked defaults to false, which leaves locked users out of the rows and the total (#547). Without
        // deactivated, v3 includes deactivated users, so the list is every account.
        var url = $"/_synapse/admin/v3/users?from={offset}&limit={limit}&dir={direction.UrlEncode()}&order_by={orderBy.UrlEncode()}&locked=true";
        if (!string.IsNullOrEmpty(searchTerm))
        {
            if (searchTerm.StartsWith("@"))
            {
                url += $"&user_id={searchTerm.UrlEncode()}";
            }
            else
            {
                url += $"&name={searchTerm.UrlEncode()}";
            }
        }
        return await GetWithCompatibilityOptionsAsync<SynapseAdminUserListResult>(url, cancellationToken);
    }

    /// <summary>
    /// Returns <c>null</c> for an unknown local user (404 <c>M_NOT_FOUND</c>, from Synapse and Tuwunel). Every other
    /// error propagates, including <c>M_UNRECOGNIZED</c> and a bare 404, which don't say whether the user exists:
    /// <c>UserService.CreateUserAsync</c> relies on this before it sends a <c>PUT</c> that would modify an account.
    /// </summary>
    public override async Task<SynapseAdminUserListResult.SynapseAdminUserListResultUser?> GetUserDetailsAsync(string userId, CancellationToken cancellationToken = default)
    {
        try
        {
            return await Homeserver.ClientHttpClient.GetFromJsonAsync<SynapseAdminUserListResult.SynapseAdminUserListResultUser>($"/_synapse/admin/v2/users/{userId.UrlEncode()}", cancellationToken: cancellationToken);
        }
        catch (LibMatrix.MatrixException ex) when (ex.ErrorCode == "M_NOT_FOUND")
        {
            return null;
        }
    }

    public override async Task DeactivateUserAsync(string userId, bool erase, CancellationToken cancellationToken = default)
    {
        var url = $"/_synapse/admin/v1/deactivate/{userId.UrlEncode()}";
        using var resp = await Homeserver.ClientHttpClient.PostAsJsonAsync(url, new { erase }, cancellationToken: cancellationToken);
        resp.EnsureSuccessStatusCode();
    }

    public override async Task QuarantineMediaByUserIdAsync(string userId, CancellationToken cancellationToken = default)
    {
        var url = $"/_synapse/admin/v1/user/{userId.UrlEncode()}/media/quarantine";
        await PostEmptyAsync(url, cancellationToken);
    }

    public override async Task<LoginResponse> LoginAsUserAsync(string userId, TimeSpan expireIn, CancellationToken cancellationToken = default)
    {
        var url = $"/_synapse/admin/v1/users/{userId.UrlEncode()}/login";
        var request = new SynapseAdminLoginAsUserRequest
        {
            ValidUntilMs = DateTimeOffset.UtcNow.Add(expireIn).ToUnixTimeMilliseconds()
        };
        using var resp = await Homeserver.ClientHttpClient.PostAsJsonAsync(url, request, cancellationToken: cancellationToken);
        resp.EnsureSuccessStatusCode();
        var loginResp = await resp.Content.ReadFromJsonAsync<LoginResponse>(cancellationToken: cancellationToken)
            ?? throw new InvalidOperationException($"Failed to deserialize shadow login response for user {userId}.");
        loginResp.UserId = userId; // Synapse only returns the access token
        return loginResp;
    }

    public override async Task<SendServerNoticeResponse?> SendServerNoticeAsync(string userId, object content, string? type = null, string? stateKey = null, CancellationToken cancellationToken = default)
    {
        var req = new SendServerNoticeRequest
        {
            UserId = userId,
            Content = content,
            Type = type,
            StateKey = stateKey
        };
        using var resp = await Homeserver.ClientHttpClient.PostAsJsonAsync("/_synapse/admin/v1/send_server_notice", req, cancellationToken: cancellationToken);
        resp.EnsureSuccessStatusCode();
        return await resp.Content.ReadFromJsonAsync<SendServerNoticeResponse>(cancellationToken: cancellationToken);
    }

    internal static string BuildUserMediaStatisticsUrl(int limit, string orderBy, string dir, string? searchTerm)
    {
        var url = $"/_synapse/admin/v1/statistics/users/media?limit={limit}&order_by={orderBy.UrlEncode()}&dir={dir.UrlEncode()}";
        if (!string.IsNullOrEmpty(searchTerm)) url += $"&search_term={searchTerm.UrlEncode()}";
        return url;
    }

    public override async Task<UserMediaStatisticsResponse?> GetUserMediaStatisticsAsync(int limit = 10, string orderBy = "media_length", string dir = "b", string? searchTerm = null, CancellationToken cancellationToken = default)
    {
        var url = BuildUserMediaStatisticsUrl(limit, orderBy, dir, searchTerm);
        return await GetWithCompatibilityOptionsAsync<UserMediaStatisticsResponse>(url, cancellationToken);
    }

    public override async Task<SynapseAdminUserListResult.SynapseAdminUserListResultUser?> UpdateUserAsync(string userId, SynapseAdminUserUpsertRequest request, CancellationToken cancellationToken = default)
    {
        using var resp = await Homeserver.ClientHttpClient.PutAsJsonAsync($"/_synapse/admin/v2/users/{userId.UrlEncode()}", request, cancellationToken: cancellationToken);
        resp.EnsureSuccessStatusCode();
        return await resp.Content.ReadFromJsonAsync<SynapseAdminUserListResult.SynapseAdminUserListResultUser>(cancellationToken: cancellationToken);
    }

    /// <summary>
    /// The response isn't read: Synapse answers <c>{"user_&lt;id&gt;_suspended": …}</c> and Tuwunel
    /// <c>{"user_id": …, "suspended": …}</c>, and the page reads the account again anyway.
    /// </summary>
    public override async Task SetUserSuspendedAsync(string userId, bool suspend, CancellationToken cancellationToken = default)
    {
        var url = $"/_synapse/admin/v1/suspend/{userId.UrlEncode()}";
        using var resp = await Homeserver.ClientHttpClient.PutAsJsonAsync(url, new { suspend }, cancellationToken: cancellationToken);
        resp.EnsureSuccessStatusCode();
    }

    public override async Task SetUserShadowBannedAsync(string userId, bool shadowBanned, CancellationToken cancellationToken = default)
    {
        var url = $"/_synapse/admin/v1/users/{userId.UrlEncode()}/shadow_ban";
        if (shadowBanned)
        {
            await PostEmptyAsync(url, cancellationToken);
        }
        else
        {
            await SendDeleteAsync(url, null, cancellationToken);
        }
    }

    /// <summary>
    /// Not <c>LibMatrix</c>'s <c>ResetPasswordAsync</c>: it defaults <c>logout_devices</c> to <c>false</c>, doesn't encode
    /// the user ID and takes no <c>CancellationToken</c>. Synapse answers <c>{}</c>, which isn't read.
    /// </summary>
    public override async Task ResetPasswordAsync(string userId, SynapseAdminResetPasswordRequest request, CancellationToken cancellationToken = default)
    {
        var url = $"/_synapse/admin/v1/reset_password/{userId.UrlEncode()}";
        using var resp = await Homeserver.ClientHttpClient.PostAsJsonAsync(url, request, cancellationToken: cancellationToken);
        resp.EnsureSuccessStatusCode();
    }

    public override async Task<SynapseAdminUserMembershipsResponse?> GetUserMembershipsAsync(string userId, CancellationToken cancellationToken = default)
    {
        return await Homeserver.ClientHttpClient.GetFromJsonAsync<SynapseAdminUserMembershipsResponse>($"/_synapse/admin/v1/users/{userId.UrlEncode()}/memberships", cancellationToken: cancellationToken);
    }

    /// <summary>
    /// Synapse documents <c>from</c> as opaque, but it is an offset (<c>next_token</c> = <c>from</c> + items returned),
    /// the same as the users and rooms lists, which also page with computed offsets.
    /// </summary>
    internal static string BuildUserMediaUrl(string userId, int from, int limit, string orderBy, string dir) =>
        $"/_synapse/admin/v1/users/{userId.UrlEncode()}/media?from={from}&limit={limit}&order_by={orderBy.UrlEncode()}&dir={dir.UrlEncode()}";

    public override async Task<SynapseAdminUserMediaResult?> GetUserMediaAsync(string userId, int from, int limit, string orderBy = "created_ts", string dir = "b", CancellationToken cancellationToken = default)
    {
        var url = BuildUserMediaUrl(userId, from, limit, orderBy, dir);
        return await GetWithCompatibilityOptionsAsync<SynapseAdminUserMediaResult>(url, cancellationToken);
    }

    /// <summary>
    /// Always the first page: the reference notes that the remaining media are reordered after each deletion, so a
    /// moving offset would skip some. Tuwunel (1.8.2, 2.0.0) serves the same parameters and result.
    /// </summary>
    public override async Task<SynapseAdminDeleteMediaResponse?> DeleteUserMediaAsync(string userId, int limit, CancellationToken cancellationToken = default)
    {
        var url = BuildUserMediaUrl(userId, 0, limit, "created_ts", "b");
        return await SendDeleteAsync<SynapseAdminDeleteMediaResponse>(url, null, cancellationToken);
    }

    public override async Task<SynapseAdminExperimentalFeaturesResponse?> GetUserExperimentalFeaturesAsync(string userId, CancellationToken cancellationToken = default)
    {
        var url = $"/_synapse/admin/v1/experimental_features/{userId.UrlEncode()}";
        return await Homeserver.ClientHttpClient.GetFromJsonAsync<SynapseAdminExperimentalFeaturesResponse>(url, cancellationToken: cancellationToken);
    }

    public override async Task SetUserExperimentalFeaturesAsync(string userId, SynapseAdminExperimentalFeaturesRequest request, CancellationToken cancellationToken = default)
    {
        var url = $"/_synapse/admin/v1/experimental_features/{userId.UrlEncode()}";
        using var resp = await Homeserver.ClientHttpClient.PutAsJsonAsync(url, request, cancellationToken: cancellationToken);
        resp.EnsureSuccessStatusCode();
    }

    public override async Task<SynapseAdminAccountValidityResponse?> RenewAccountValidityAsync(SynapseAdminAccountValidityRequest request, CancellationToken cancellationToken = default)
    {
        const string url = "/_synapse/admin/v1/account_validity/validity";
        using var resp = await Homeserver.ClientHttpClient.PostAsJsonAsync(url, request, cancellationToken: cancellationToken);
        resp.EnsureSuccessStatusCode();
        return await resp.Content.ReadFromJsonAsync<SynapseAdminAccountValidityResponse>(cancellationToken: cancellationToken);
    }

    // --- User Devices (#598) ---

    internal static string BuildUserDevicesUrl(string userId) =>
        $"/_synapse/admin/v2/users/{userId.UrlEncode()}/devices";

    /// <summary>
    /// The device ID takes <see cref="Uri.EscapeDataString"/>, not form encoding: clients choose device IDs, which may
    /// contain a space, and a path keeps the <c>+</c> that form encoding sends for it (as for room aliases, #580).
    /// </summary>
    internal static string BuildUserDeviceUrl(string userId, string deviceId) =>
        $"/_synapse/admin/v2/users/{userId.UrlEncode()}/devices/{Uri.EscapeDataString(deviceId)}";

    public override async Task<SynapseAdminUserDeviceListResult?> GetUserDevicesAsync(string userId, CancellationToken cancellationToken = default)
    {
        return await Homeserver.ClientHttpClient.GetFromJsonAsync<SynapseAdminUserDeviceListResult>(BuildUserDevicesUrl(userId), cancellationToken: cancellationToken);
    }

    /// <summary>Synapse and Tuwunel answer <c>{}</c>, which isn't read, and <c>404</c> for a device the user doesn't have.</summary>
    public override async Task RenameUserDeviceAsync(string userId, string deviceId, SynapseAdminDeviceUpdateRequest request, CancellationToken cancellationToken = default)
    {
        using var resp = await Homeserver.ClientHttpClient.PutAsJsonAsync(BuildUserDeviceUrl(userId, deviceId), request, cancellationToken: cancellationToken);
        resp.EnsureSuccessStatusCode();
    }

    /// <summary>
    /// Used for one device as well: Synapse's single-device <c>DELETE</c> calls the same handler. Synapse and Tuwunel
    /// answer <c>{}</c>, which isn't read, also for device IDs the user doesn't have.
    /// </summary>
    public override async Task DeleteUserDevicesAsync(string userId, SynapseAdminDeleteDevicesRequest request, CancellationToken cancellationToken = default)
    {
        var url = $"/_synapse/admin/v2/users/{userId.UrlEncode()}/delete_devices";
        using var resp = await Homeserver.ClientHttpClient.PostAsJsonAsync(url, request, cancellationToken: cancellationToken);
        resp.EnsureSuccessStatusCode();
    }

    public override async Task<SynapseAdminWhoisResponse?> GetUserWhoisAsync(string userId, CancellationToken cancellationToken = default)
    {
        var url = $"/_synapse/admin/v1/whois/{userId.UrlEncode()}";
        return await Homeserver.ClientHttpClient.GetFromJsonAsync<SynapseAdminWhoisResponse>(url, cancellationToken: cancellationToken);
    }

    /// <summary>
    /// Our own call instead of <c>LibMatrix</c>'s <c>DeleteAllMessages</c>, which leaves out an empty <c>rooms</c>
    /// although Synapse requires it (#600).
    /// </summary>
    public override async Task<SynapseAdminUserRedactResponse?> RedactUserEventsAsync(string userId, SynapseAdminUserRedactRequest request, CancellationToken cancellationToken = default)
    {
        var url = $"/_synapse/admin/v1/user/{userId.UrlEncode()}/redact";
        using var resp = await Homeserver.ClientHttpClient.PostAsJsonAsync(url, request, cancellationToken: cancellationToken);
        resp.EnsureSuccessStatusCode();
        return await resp.Content.ReadFromJsonAsync<SynapseAdminUserRedactResponse>(cancellationToken: cancellationToken);
    }

    /// <summary>
    /// Synapse answers <c>404</c> for a redaction it doesn't know: its docs keep the status 24 hours after the task
    /// ends, or until Synapse restarts (#600).
    /// </summary>
    public override Task<SynapseAdminUserRedactStatusResponse?> GetUserRedactionStatusAsync(string redactId, CancellationToken cancellationToken = default) =>
        GetOptionalStatusAsync<SynapseAdminUserRedactStatusResponse>(
            $"/_synapse/admin/v1/user/redact_status/{redactId.UrlEncode()}", cancellationToken);

    // --- Room Management ---

    public override async Task<SynapseAdminRoomListResult?> GetRoomListAsync(int offset, int limit, string orderBy, string direction, string? searchTerm = null, bool? publicRooms = null, bool? emptyRooms = null, CancellationToken cancellationToken = default)
    {
        var url = $"/_synapse/admin/v1/rooms?from={offset}&limit={limit}&dir={direction.UrlEncode()}&order_by={orderBy.UrlEncode()}";
        if (!string.IsNullOrEmpty(searchTerm)) url += $"&search_term={searchTerm.UrlEncode()}";
        if (publicRooms.HasValue) url += $"&public_rooms={(publicRooms.Value ? "true" : "false")}";
        if (emptyRooms.HasValue) url += $"&empty_rooms={(emptyRooms.Value ? "true" : "false")}";
        return await Homeserver.ClientHttpClient.GetFromJsonAsync<SynapseAdminRoomListResult>(url, cancellationToken: cancellationToken);
    }

    public override async Task<SynapseAdminRoomListResult.SynapseAdminRoomListResultRoom?> GetRoomDetailsAsync(string roomId, CancellationToken cancellationToken = default)
    {
        return await Homeserver.ClientHttpClient.GetFromJsonAsync<SynapseAdminRoomListResult.SynapseAdminRoomListResultRoom>($"/_synapse/admin/v1/rooms/{roomId.UrlEncode()}", cancellationToken: cancellationToken);
    }

    public override async Task<SynapseAdminRoomMemberListResult?> GetRoomMembersAsync(string roomId, CancellationToken cancellationToken = default)
    {
        var url = $"/_synapse/admin/v1/rooms/{roomId.UrlEncode()}/members";
        return await Homeserver.ClientHttpClient.GetFromJsonAsync<SynapseAdminRoomMemberListResult>(url, cancellationToken: cancellationToken);
    }

    public override async Task<SynapseAdminRoomStateResult?> GetRoomStateAsync(string roomId, string? type = null, CancellationToken cancellationToken = default)
    {
        var url = string.IsNullOrWhiteSpace(type)
            ? $"/_synapse/admin/v1/rooms/{roomId.UrlEncode()}/state"
            : $"/_synapse/admin/v1/rooms/{roomId.UrlEncode()}/state?type={type.UrlEncode()}";
        return await Homeserver.ClientHttpClient.GetFromJsonAsync<SynapseAdminRoomStateResult>(url, cancellationToken: cancellationToken);
    }

    public override async Task<SynapseAdminRoomMediaListResult?> GetRoomMediaListAsync(string roomId, CancellationToken cancellationToken = default)
    {
        var url = $"/_synapse/admin/v1/room/{roomId.UrlEncode()}/media";
        return await Homeserver.ClientHttpClient.GetFromJsonAsync<SynapseAdminRoomMediaListResult>(url, cancellationToken: cancellationToken);
    }

    public override async Task<SynapseAdminRoomDeleteResponse?> DeleteRoomAsync(string roomId, SynapseAdminRoomDeleteRequest request, CancellationToken cancellationToken = default)
    {
        var url = $"/_synapse/admin/v2/rooms/{roomId.UrlEncode()}";
        return await SendDeleteAsync<SynapseAdminRoomDeleteResponse>(url,
            new StringContent(JsonSerializer.Serialize(request), Encoding.UTF8, "application/json"), cancellationToken);
    }

    public override Task<SynapseAdminRoomDeleteStatusResponse?> GetRoomDeleteStatusAsync(string deleteId, CancellationToken cancellationToken = default) =>
        GetOptionalStatusAsync<SynapseAdminRoomDeleteStatusResponse>(
            $"/_synapse/admin/v2/rooms/delete_status/{deleteId.UrlEncode()}", cancellationToken);

    public override Task<SynapseAdminRoomDeleteStatusListResponse?> GetRoomDeleteStatusesAsync(string roomId, CancellationToken cancellationToken = default) =>
        GetOptionalStatusAsync<SynapseAdminRoomDeleteStatusListResponse>(
            $"/_synapse/admin/v2/rooms/{roomId.UrlEncode()}/delete_status", cancellationToken);

    public override async Task QuarantineMediaByRoomIdAsync(string roomId, CancellationToken cancellationToken = default)
    {
        var url = $"/_synapse/admin/v1/room/{roomId.UrlEncode()}/media/quarantine";
        await PostEmptyAsync(url, cancellationToken);
    }

    public override async Task BlockRoomAsync(string roomId, bool block, CancellationToken cancellationToken = default)
    {
        var url = $"/_synapse/admin/v1/rooms/{roomId.UrlEncode()}/block";
        using var resp = await Homeserver.ClientHttpClient.PutAsJsonAsync(url, new { block }, cancellationToken: cancellationToken);
        resp.EnsureSuccessStatusCode();
    }

    public override Task<SynapseAdminRoomBlockStatusResponse?> GetRoomBlockStatusAsync(string roomId, CancellationToken cancellationToken = default) =>
        GetWithCompatibilityOptionsAsync<SynapseAdminRoomBlockStatusResponse>(
            $"/_synapse/admin/v1/rooms/{roomId.UrlEncode()}/block", cancellationToken);

    /// <summary>
    /// Sends <c>{}</c> for the signed-in admin, Synapse's default, or <c>{"user_id": …}</c>. Synapse answers <c>{}</c>,
    /// which isn't read: it doesn't say whether the user was invited (#587).
    /// </summary>
    public override async Task MakeRoomAdminAsync(string roomId, string? userId, CancellationToken cancellationToken = default)
    {
        var url = $"/_synapse/admin/v1/rooms/{roomId.UrlEncode()}/make_room_admin";
        var request = new SynapseAdminMakeRoomAdminRequest { UserId = userId };
        using var resp = await Homeserver.ClientHttpClient.PostAsJsonAsync(url, request, cancellationToken: cancellationToken);
        resp.EnsureSuccessStatusCode();
    }

    /// <summary>
    /// A room ID stays form-encoded, as before #606; an alias takes <c>Uri.EscapeDataString</c>, because form encoding
    /// sends a space as '+', which a path keeps (#580). Each server becomes a <c>server_name</c> query parameter.
    /// </summary>
    public override async Task<SynapseAdminJoinRoomResponse?> JoinUserToRoomAsync(string roomIdOrAlias, string userId, IReadOnlyList<string>? serverNames = null, CancellationToken cancellationToken = default)
    {
        var path = roomIdOrAlias.StartsWith('#') ? Uri.EscapeDataString(roomIdOrAlias) : roomIdOrAlias.UrlEncode();
        var url = $"/_synapse/admin/v1/join/{path}";
        if (serverNames is { Count: > 0 })
        {
            url += "?" + string.Join("&", serverNames.Select(server => $"server_name={server.UrlEncode()}"));
        }
        var request = new SynapseAdminJoinRoomRequest { UserId = userId };
        using var resp = await Homeserver.ClientHttpClient.PostAsJsonAsync(url, request, cancellationToken: cancellationToken);
        resp.EnsureSuccessStatusCode();
        return await resp.Content.ReadFromJsonAsync<SynapseAdminJoinRoomResponse>(cancellationToken: cancellationToken);
    }

    public override async Task<RoomStatisticsResponse?> GetLargestRoomsAsync(CancellationToken cancellationToken = default)
    {
        return await Homeserver.ClientHttpClient.GetFromJsonAsync<RoomStatisticsResponse>("/_synapse/admin/v1/statistics/database/rooms", cancellationToken: cancellationToken);
    }

    /// <summary>
    /// A null <paramref name="from"/> is left out on purpose for the first page (#549). The Admin API page calls
    /// <c>from</c> required, but Synapse (v1.165.0, which tests <c>?dir=b</c> without it) and Tuwunel (1.8.1) start
    /// backward history at the newest event when it is missing, as the Client-Server <c>/messages</c> does. Don't send
    /// a made-up token such as <c>END</c> instead: tokens are server-specific.
    /// </summary>
    public override async Task<SynapseAdminRoomMessagesResponse?> GetRoomMessagesAsync(string roomId, int? limit = null, string? from = null, string? dir = null, string? filter = null, string? to = null, CancellationToken cancellationToken = default)
    {
        var url = $"/_synapse/admin/v1/rooms/{roomId.UrlEncode()}/messages";
        var query = new List<string>();
        if (limit.HasValue) query.Add($"limit={limit}");
        if (!string.IsNullOrEmpty(from)) query.Add($"from={from.UrlEncode()}");
        if (!string.IsNullOrEmpty(dir)) query.Add($"dir={dir.UrlEncode()}");
        if (!string.IsNullOrEmpty(filter)) query.Add($"filter={filter.UrlEncode()}");
        if (!string.IsNullOrEmpty(to)) query.Add($"to={to.UrlEncode()}");
        if (query.Count > 0) url += "?" + string.Join("&", query);

        return await Homeserver.ClientHttpClient.GetFromJsonAsync<SynapseAdminRoomMessagesResponse>(url, cancellationToken: cancellationToken);
    }

    public override async Task<SynapseAdminPurgeHistoryResponse?> PurgeRoomHistoryAsync(string roomId, SynapseAdminPurgeHistoryRequest request, CancellationToken cancellationToken = default)
    {
        var url = $"/_synapse/admin/v1/purge_history/{roomId.UrlEncode()}";
        using var resp = await Homeserver.ClientHttpClient.PostAsJsonAsync(url, request, cancellationToken: cancellationToken);
        resp.EnsureSuccessStatusCode();
        return await resp.Content.ReadFromJsonAsync<SynapseAdminPurgeHistoryResponse>(cancellationToken: cancellationToken);
    }

    public override async Task<SynapseAdminPurgeHistoryStatusResponse?> GetPurgeHistoryStatusAsync(string purgeId, CancellationToken cancellationToken = default)
    {
        var url = $"/_synapse/admin/v1/purge_history_status/{purgeId.UrlEncode()}";
        return await Homeserver.ClientHttpClient.GetFromJsonAsync<SynapseAdminPurgeHistoryStatusResponse>(url, cancellationToken: cancellationToken);
    }

    // --- Federation ---

    /// <summary>
    /// <c>from</c> is the <c>next_token</c> of the previous page, passed back unchanged (#551). Synapse documents it
    /// as opaque, so the first request leaves it out instead of sending an offset of <c>0</c>.
    /// </summary>
    public override async Task<SynapseAdminDestinationListResult?> GetFederationDestinationListAsync(string? from, int limit, string direction, CancellationToken cancellationToken = default)
    {
        var fromQuery = from == null ? "" : $"from={from.UrlEncode()}&";
        var url = $"/_synapse/admin/v1/federation/destinations?{fromQuery}limit={limit}&dir={direction.UrlEncode()}";
        return await GetWithCompatibilityOptionsAsync<SynapseAdminDestinationListResult>(url, cancellationToken);
    }

    public override async Task ResetFederationConnectionTimeoutAsync(string destination, CancellationToken cancellationToken = default)
    {
        var url = $"/_synapse/admin/v1/federation/destinations/{destination.UrlEncode()}/reset_connection";
        await PostEmptyAsync(url, cancellationToken);
    }

    // --- Event Reports ---

    /// <summary>
    /// Each set filter goes out under its documented name (#588). Synapse matches <c>room_id</c> and <c>user_id</c> as
    /// substrings and <c>event_sender_user_id</c> exactly, and counts <c>total</c> with the same filter.
    /// </summary>
    public override async Task<SynapseAdminEventReportListResult?> GetEventReportListAsync(int offset, int limit, string direction, EventReportListFilter? filter = null, CancellationToken cancellationToken = default)
    {
        var url = $"/_synapse/admin/v1/event_reports?from={offset}&limit={limit}&dir={direction.UrlEncode()}";
        if (!string.IsNullOrEmpty(filter?.RoomId)) url += $"&room_id={filter.RoomId.UrlEncode()}";
        if (!string.IsNullOrEmpty(filter?.ReporterUserId)) url += $"&user_id={filter.ReporterUserId.UrlEncode()}";
        if (!string.IsNullOrEmpty(filter?.SenderUserId)) url += $"&event_sender_user_id={filter.SenderUserId.UrlEncode()}";
        return await GetWithCompatibilityOptionsAsync<SynapseAdminEventReportListResult>(url, cancellationToken);
    }

    /// <summary>
    /// <c>null</c> when Synapse answers 404 (<c>M_NOT_FOUND</c>, or a bare 404): the report doesn't exist, or its event
    /// was purged or its room deleted, because Synapse's query joins the stored event and the room state (#588). The
    /// integer <c>id</c> needs the compatibility options.
    /// </summary>
    public override async Task<SynapseAdminEventReportDetailsResponse?> GetEventReportDetailsAsync(string reportId, CancellationToken cancellationToken = default)
    {
        var url = $"/_synapse/admin/v1/event_reports/{reportId.UrlEncode()}";
        try
        {
            return await GetWithCompatibilityOptionsAsync<SynapseAdminEventReportDetailsResponse>(url, cancellationToken);
        }
        catch (HttpRequestException ex) when (ex.StatusCode == System.Net.HttpStatusCode.NotFound)
        {
            return null;
        }
        catch (LibMatrix.MatrixException ex) when (ex.ErrorCode == "M_NOT_FOUND")
        {
            return null;
        }
    }

    public override async Task DeleteEventReportAsync(string reportId, CancellationToken cancellationToken = default)
    {
        var url = $"/_synapse/admin/v1/event_reports/{reportId.UrlEncode()}";
        await SendDeleteAsync(url, null, cancellationToken);
    }

    // --- Event Forensics ---

    public override async Task<SynapseAdminFetchEventResponse?> FetchEventAsync(string eventId, CancellationToken cancellationToken = default)
    {
        var url = $"/_synapse/admin/v1/fetch_event/{eventId.UrlEncode()}";
        try
        {
            return await Homeserver.ClientHttpClient.GetFromJsonAsync<SynapseAdminFetchEventResponse>(url, cancellationToken: cancellationToken);
        }
        catch (HttpRequestException ex) when (ex.StatusCode == System.Net.HttpStatusCode.NotFound)
        {
            return null;
        }
        catch (LibMatrix.MatrixException ex) when (ex.ErrorCode == "M_NOT_FOUND")
        {
            return null;
        }
    }

    /// <summary>
    /// The events around <paramref name="eventId"/> in <paramref name="roomId"/>, with the admin bypass of visibility
    /// (#588). <c>null</c> when Synapse answers 404 (<c>M_NOT_FOUND</c>, or a bare 404): the event is unknown or not in
    /// that room. Synapse splits <paramref name="limit"/> into <c>floor(limit / 2)</c> events before and the rest after.
    /// Tuwunel (1.8.2, 2.0.0) serves the same route with the same split, order and 404, so it needs no override.
    /// </summary>
    public override Task<SynapseAdminEventContextResponse?> GetEventContextAsync(string roomId, string eventId, int limit, CancellationToken cancellationToken = default) =>
        GetEventContextAsync<SynapseAdminEventContextResponse>(roomId, eventId, limit, cancellationToken);

    /// <summary>The same request as <see cref="GetEventContextAsync(string, string, int, CancellationToken)"/>, with the events typed as room messages (#588).</summary>
    public override Task<SynapseAdminRoomMessageContextResponse?> GetRoomMessageContextAsync(string roomId, string eventId, int limit, CancellationToken cancellationToken = default) =>
        GetEventContextAsync<SynapseAdminRoomMessageContextResponse>(roomId, eventId, limit, cancellationToken);

    private async Task<T?> GetEventContextAsync<T>(string roomId, string eventId, int limit, CancellationToken cancellationToken) where T : class
    {
        var url = $"/_synapse/admin/v1/rooms/{roomId.UrlEncode()}/context/{eventId.UrlEncode()}?limit={limit}";
        try
        {
            return await Homeserver.ClientHttpClient.GetFromJsonAsync<T>(url, cancellationToken: cancellationToken);
        }
        catch (HttpRequestException ex) when (ex.StatusCode == System.Net.HttpStatusCode.NotFound)
        {
            return null;
        }
        catch (LibMatrix.MatrixException ex) when (ex.ErrorCode == "M_NOT_FOUND")
        {
            return null;
        }
    }

    /// <summary>
    /// The closest event to <paramref name="ts"/> (Unix milliseconds) in direction <paramref name="dir"/> (#588).
    /// <c>null</c> when the homeserver finds none (404 <c>M_NOT_FOUND</c>, or a bare 404). Synapse and Tuwunel
    /// (1.8.2, 2.0.0) may ask other servers first and fetch the event they return; they decide differently when to
    /// ask (SPEC.md §10), which can change the event found, not what it means.
    /// </summary>
    public override async Task<SynapseAdminTimestampToEventResponse?> GetEventForTimestampAsync(string roomId, long ts, string dir, CancellationToken cancellationToken = default)
    {
        var url = $"/_synapse/admin/v1/rooms/{roomId.UrlEncode()}/timestamp_to_event?ts={ts}&dir={dir.UrlEncode()}";
        try
        {
            return await Homeserver.ClientHttpClient.GetFromJsonAsync<SynapseAdminTimestampToEventResponse>(url, cancellationToken: cancellationToken);
        }
        catch (HttpRequestException ex) when (ex.StatusCode == System.Net.HttpStatusCode.NotFound)
        {
            return null;
        }
        catch (LibMatrix.MatrixException ex) when (ex.ErrorCode == "M_NOT_FOUND")
        {
            return null;
        }
    }

    /// <summary>
    /// The space hierarchy below <paramref name="roomId"/> (#588), without visibility checks and without asking other
    /// servers. <paramref name="from"/> is the previous page's <c>next_batch</c>, passed back unchanged, and is left out
    /// for the first page; Synapse accepts it only with the same room and <paramref name="maxDepth"/>. An unknown room
    /// answers <c>200</c> with no rooms, so there is no <c>null</c> case. Tuwunel (1.8.2, 2.0.0) serves the same route
    /// with the same cap of 50 and needs no override.
    /// </summary>
    public override async Task<SynapseAdminRoomHierarchyResponse?> GetRoomHierarchyAsync(string roomId, string? from, int limit, int maxDepth, CancellationToken cancellationToken = default)
    {
        var url = $"/_synapse/admin/v1/rooms/{roomId.UrlEncode()}/hierarchy?limit={limit}&max_depth={maxDepth}";
        if (from != null) url += $"&from={from.UrlEncode()}";
        return await Homeserver.ClientHttpClient.GetFromJsonAsync<SynapseAdminRoomHierarchyResponse>(url, cancellationToken: cancellationToken);
    }

    // --- Registration Tokens ---

    public override async Task<List<SynapseAdminRegistrationTokenListResult.SynapseAdminRegistrationTokenListResultToken>> GetRegistrationTokensAsync(CancellationToken cancellationToken = default)
    {
        var url = "/_synapse/admin/v1/registration_tokens";
        var resp = await Homeserver.ClientHttpClient.GetFromJsonAsync<SynapseAdminRegistrationTokenListResult>(url, cancellationToken: cancellationToken);
        return resp?.RegistrationTokens ?? [];
    }

    public override async Task<SynapseAdminRegistrationTokenListResult.SynapseAdminRegistrationTokenListResultToken?> CreateRegistrationTokenAsync(SynapseAdminRegistrationTokenCreateRequest request, CancellationToken cancellationToken = default)
    {
        var url = "/_synapse/admin/v1/registration_tokens/new";
        using var resp = await Homeserver.ClientHttpClient.PostAsJsonAsync(url, request, cancellationToken: cancellationToken);
        resp.EnsureSuccessStatusCode();
        return await resp.Content.ReadFromJsonAsync<SynapseAdminRegistrationTokenListResult.SynapseAdminRegistrationTokenListResultToken>(cancellationToken: cancellationToken);
    }

    public override async Task UpdateRegistrationTokenAsync(string token, SynapseAdminRegistrationTokenUpdateRequest request, CancellationToken cancellationToken = default)
    {
        var url = $"/_synapse/admin/v1/registration_tokens/{token.UrlEncode()}";
        using var resp = await Homeserver.ClientHttpClient.PutAsJsonAsync(url, request, cancellationToken: cancellationToken);
        resp.EnsureSuccessStatusCode();
    }

    public override async Task DeleteRegistrationTokenAsync(string token, CancellationToken cancellationToken = default)
    {
        var url = $"/_synapse/admin/v1/registration_tokens/{token.UrlEncode()}";
        await SendDeleteAsync(url, null, cancellationToken);
    }

    // --- Server Admin ---

    public override async Task<SynapseVersionResponse?> GetSynapseVersionAsync(CancellationToken cancellationToken = default)
    {
        return await Homeserver.ClientHttpClient.GetFromJsonAsync<SynapseVersionResponse>(GatewayConstants.ServerVersionPath, cancellationToken: cancellationToken);
    }

    // --- Media ---

    /// <summary>
    /// Returns <c>null</c> for media the homeserver doesn't know, local or uncached remote (404 <c>M_NOT_FOUND</c>,
    /// from Synapse and Tuwunel). Every other error propagates, including <c>M_UNRECOGNIZED</c> and a bare 404, which
    /// don't say whether the media exists: the room gallery retries a failed lookup, but not a <c>null</c> one (#623).
    /// </summary>
    public override async Task<SynapseAdminMediaMetadataResponse.MediaInfo?> GetMediaMetadataAsync(string serverName, string mediaId, CancellationToken cancellationToken = default)
    {
        var url = $"/_synapse/admin/v1/media/{serverName.UrlEncode()}/{mediaId.UrlEncode()}";
        try
        {
            var result = await Homeserver.ClientHttpClient.GetFromJsonAsync<SynapseAdminMediaMetadataResponse>(url, cancellationToken: cancellationToken);
            return result?.Info;
        }
        catch (LibMatrix.MatrixException ex) when (ex.ErrorCode == "M_NOT_FOUND")
        {
            return null;
        }
    }

    public override async Task<SynapseAdminMediaMetadataResponse.MediaInfo?> GetMediaMetadataAsync(string mxcUri, CancellationToken cancellationToken = default)
    {
        var mxc = MxcUri.Parse(mxcUri);
        return await GetMediaMetadataAsync(mxc.ServerName, mxc.MediaId, cancellationToken);
    }

    public override async Task QuarantineMediaAsync(string serverName, string mediaId, CancellationToken cancellationToken = default)
    {
        var url = $"/_synapse/admin/v1/media/quarantine/{serverName.UrlEncode()}/{mediaId.UrlEncode()}";
        await PostEmptyAsync(url, cancellationToken);
    }

    public override async Task UnquarantineMediaAsync(string serverName, string mediaId, CancellationToken cancellationToken = default)
    {
        var url = $"/_synapse/admin/v1/media/unquarantine/{serverName.UrlEncode()}/{mediaId.UrlEncode()}";
        await PostEmptyAsync(url, cancellationToken);
    }

    /// <summary>
    /// Sends no body on purpose (#550). The reference's example shows <c>{}</c>, but neither Synapse's handler nor
    /// Tuwunel's reads a body, and Synapse's own test sends none. RFC 9110 §9.3.5 warns that servers and proxies may
    /// reject content on a DELETE. If a supported homeserver turns out to need <c>{}</c>, test that version behind
    /// its proxy before adding a body.
    /// </summary>
    public override async Task DeleteMediaAsync(string serverName, string mediaId, CancellationToken cancellationToken = default)
    {
        var url = $"/_synapse/admin/v1/media/{serverName.UrlEncode()}/{mediaId.UrlEncode()}";
        await SendDeleteAsync(url, null, cancellationToken);
    }

    public override async Task ProtectMediaAsync(string serverName, string mediaId, CancellationToken cancellationToken = default)
    {
        var url = $"/_synapse/admin/v1/media/protect/{mediaId.UrlEncode()}";
        await PostEmptyAsync(url, cancellationToken);
    }

    public override async Task UnprotectMediaAsync(string serverName, string mediaId, CancellationToken cancellationToken = default)
    {
        var url = $"/_synapse/admin/v1/media/unprotect/{mediaId.UrlEncode()}";
        await PostEmptyAsync(url, cancellationToken);
    }

    public override async Task<SynapseAdminPurgeMediaCacheResponse?> PurgeRemoteMediaCacheAsync(long beforeTs, CancellationToken cancellationToken = default)
    {
        var url = $"/_synapse/admin/v1/purge_media_cache?before_ts={beforeTs}";
        using var resp = await Homeserver.ClientHttpClient.PostAsJsonAsync(url, new { }, cancellationToken: cancellationToken);
        resp.EnsureSuccessStatusCode();
        return await resp.Content.ReadFromJsonAsync<SynapseAdminPurgeMediaCacheResponse>(cancellationToken: cancellationToken);
    }

    public override async Task<SynapseAdminDeleteMediaResponse?> DeleteLocalMediaAsync(long beforeTs, long sizeGt, bool keepProfiles, CancellationToken cancellationToken = default)
    {
        var url = $"/_synapse/admin/v1/media/delete?before_ts={beforeTs}&size_gt={sizeGt}&keep_profiles={keepProfiles.ToString().ToLower()}";
        using var resp = await Homeserver.ClientHttpClient.PostAsJsonAsync(url, new { }, cancellationToken: cancellationToken);
        resp.EnsureSuccessStatusCode();
        return await resp.Content.ReadFromJsonAsync<SynapseAdminDeleteMediaResponse>(cancellationToken: cancellationToken);
    }

    // --- Background Updates ---

    public override async Task<SynapseAdminBackgroundUpdatesStatusResponse?> GetBackgroundUpdatesStatusAsync(CancellationToken cancellationToken = default)
    {
        return await Homeserver.ClientHttpClient.GetFromJsonAsync<SynapseAdminBackgroundUpdatesStatusResponse>("/_synapse/admin/v1/background_updates/status", cancellationToken: cancellationToken);
    }

    public override async Task<SynapseAdminBackgroundUpdatesEnabledResponse?> SetBackgroundUpdatesEnabledAsync(bool enabled, CancellationToken cancellationToken = default)
    {
        using var resp = await Homeserver.ClientHttpClient.PostAsJsonAsync("/_synapse/admin/v1/background_updates/enabled", new { enabled }, cancellationToken: cancellationToken);
        resp.EnsureSuccessStatusCode();
        return await resp.Content.ReadFromJsonAsync<SynapseAdminBackgroundUpdatesEnabledResponse>(cancellationToken: cancellationToken);
    }

    public override async Task StartBackgroundUpdatesJobAsync(string jobName, CancellationToken cancellationToken = default)
    {
        using var resp = await Homeserver.ClientHttpClient.PostAsJsonAsync("/_synapse/admin/v1/background_updates/start_job", new { job_name = jobName }, cancellationToken: cancellationToken);
        resp.EnsureSuccessStatusCode();
    }
}
