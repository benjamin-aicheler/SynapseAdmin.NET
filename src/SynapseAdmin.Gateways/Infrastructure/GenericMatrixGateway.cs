using LibMatrix.Homeservers;
using SynapseAdmin.Gateways.Models;
using SynapseAdmin.Gateways.Models.Responses;
using SynapseAdmin.Gateways.Models.Requests;

namespace SynapseAdmin.Gateways.Infrastructure;

/// <summary>
/// A generic implementation of the Matrix gateway for non-Synapse servers.
/// Currently only implements standard CS API methods; every admin method refuses with
/// <see cref="OperationNotSupportedByHomeserverException"/>.
/// </summary>
internal class GenericMatrixGateway(AuthenticatedHomeserverGeneric homeserver) : MatrixGatewayBase(homeserver)
{
    public override Task<UserListResponse?> GetUserListAsync(int offset, int limit, string orderBy, string direction, string? searchTerm = null, CancellationToken cancellationToken = default) => throw new OperationNotSupportedByHomeserverException();
    public override Task<UserListResponse.User?> GetUserDetailsAsync(string userId, CancellationToken cancellationToken = default) => throw new OperationNotSupportedByHomeserverException();
    public override Task DeactivateUserAsync(string userId, bool erase, CancellationToken cancellationToken = default) => throw new OperationNotSupportedByHomeserverException();
    public override Task QuarantineMediaByUserIdAsync(string userId, CancellationToken cancellationToken = default) => throw new OperationNotSupportedByHomeserverException();
    public override Task<AccessTokenResponse> LoginAsUserAsync(string userId, TimeSpan expireIn, CancellationToken cancellationToken = default) => throw new OperationNotSupportedByHomeserverException();
    public override Task<SendServerNoticeResponse?> SendServerNoticeAsync(string userId, object content, string? type = null, string? stateKey = null, CancellationToken cancellationToken = default) => throw new OperationNotSupportedByHomeserverException();
    public override Task<UserMediaStatisticsResponse?> GetUserMediaStatisticsAsync(int limit = 10, string orderBy = "media_length", string dir = "b", string? searchTerm = null, CancellationToken cancellationToken = default) => throw new OperationNotSupportedByHomeserverException();
    public override Task<UserListResponse.User?> UpdateUserAsync(string userId, UserUpsertRequest request, CancellationToken cancellationToken = default) => throw new OperationNotSupportedByHomeserverException();
    public override Task SetUserSuspendedAsync(string userId, bool suspend, CancellationToken cancellationToken = default) => throw new OperationNotSupportedByHomeserverException();
    public override Task SetUserShadowBannedAsync(string userId, bool shadowBanned, CancellationToken cancellationToken = default) => throw new OperationNotSupportedByHomeserverException();
    public override Task ResetPasswordAsync(string userId, ResetPasswordRequest request, CancellationToken cancellationToken = default) => throw new OperationNotSupportedByHomeserverException();
    public override Task<UserMembershipsResponse?> GetUserMembershipsAsync(string userId, CancellationToken cancellationToken = default) => throw new OperationNotSupportedByHomeserverException();
    public override Task<UserMediaResponse?> GetUserMediaAsync(string userId, int from, int limit, string orderBy = "created_ts", string dir = "b", CancellationToken cancellationToken = default) => throw new OperationNotSupportedByHomeserverException();
    public override Task<DeleteMediaResponse?> DeleteUserMediaAsync(string userId, int limit, CancellationToken cancellationToken = default) => throw new OperationNotSupportedByHomeserverException();
    public override Task<ExperimentalFeaturesResponse?> GetUserExperimentalFeaturesAsync(string userId, CancellationToken cancellationToken = default) => throw new OperationNotSupportedByHomeserverException();
    public override Task SetUserExperimentalFeaturesAsync(string userId, ExperimentalFeaturesRequest request, CancellationToken cancellationToken = default) => throw new OperationNotSupportedByHomeserverException();
    public override Task<AccountValidityResponse?> RenewAccountValidityAsync(AccountValidityRequest request, CancellationToken cancellationToken = default) => throw new OperationNotSupportedByHomeserverException();
    public override Task<UserDeviceListResponse?> GetUserDevicesAsync(string userId, CancellationToken cancellationToken = default) => throw new OperationNotSupportedByHomeserverException();
    public override Task RenameUserDeviceAsync(string userId, string deviceId, DeviceUpdateRequest request, CancellationToken cancellationToken = default) => throw new OperationNotSupportedByHomeserverException();
    public override Task DeleteUserDevicesAsync(string userId, DeleteDevicesRequest request, CancellationToken cancellationToken = default) => throw new OperationNotSupportedByHomeserverException();
    public override Task<WhoisResponse?> GetUserWhoisAsync(string userId, CancellationToken cancellationToken = default) => throw new OperationNotSupportedByHomeserverException();
    public override Task<UserRedactResponse?> RedactUserEventsAsync(string userId, UserRedactRequest request, CancellationToken cancellationToken = default) => throw new OperationNotSupportedByHomeserverException();
    public override Task<UserRedactStatusResponse?> GetUserRedactionStatusAsync(string redactId, CancellationToken cancellationToken = default) => throw new OperationNotSupportedByHomeserverException();
    public override Task<RoomListResponse?> GetRoomListAsync(int offset, int limit, string orderBy, string direction, string? searchTerm = null, bool? publicRooms = null, bool? emptyRooms = null, CancellationToken cancellationToken = default) => throw new OperationNotSupportedByHomeserverException();
    public override Task<RoomListResponse.Room?> GetRoomDetailsAsync(string roomId, CancellationToken cancellationToken = default) => throw new OperationNotSupportedByHomeserverException();
    public override Task<RoomMemberListResponse?> GetRoomMembersAsync(string roomId, CancellationToken cancellationToken = default) => throw new OperationNotSupportedByHomeserverException();
    public override Task<RoomStateResponse?> GetRoomStateAsync(string roomId, string? type = null, CancellationToken cancellationToken = default) => throw new OperationNotSupportedByHomeserverException();
    public override Task<RoomMediaListResponse?> GetRoomMediaListAsync(string roomId, CancellationToken cancellationToken = default) => throw new OperationNotSupportedByHomeserverException();
    public override Task<RoomDeleteResponse?> DeleteRoomAsync(string roomId, RoomDeleteRequest request, CancellationToken cancellationToken = default) => throw new OperationNotSupportedByHomeserverException();
    public override Task<RoomDeleteStatusResponse?> GetRoomDeleteStatusAsync(string deleteId, CancellationToken cancellationToken = default) => throw new OperationNotSupportedByHomeserverException();
    public override Task<RoomDeleteStatusListResponse?> GetRoomDeleteStatusesAsync(string roomId, CancellationToken cancellationToken = default) => throw new OperationNotSupportedByHomeserverException();
    public override Task QuarantineMediaByRoomIdAsync(string roomId, CancellationToken cancellationToken = default) => throw new OperationNotSupportedByHomeserverException();
    public override Task BlockRoomAsync(string roomId, bool block, CancellationToken cancellationToken = default) => throw new OperationNotSupportedByHomeserverException();
    public override Task<RoomBlockStatusResponse?> GetRoomBlockStatusAsync(string roomId, CancellationToken cancellationToken = default) => throw new OperationNotSupportedByHomeserverException();
    public override Task MakeRoomAdminAsync(string roomId, string? userId, CancellationToken cancellationToken = default) => throw new OperationNotSupportedByHomeserverException();
    public override Task<JoinRoomResponse?> JoinUserToRoomAsync(string roomIdOrAlias, string userId, IReadOnlyList<string>? serverNames = null, CancellationToken cancellationToken = default) => throw new OperationNotSupportedByHomeserverException();
    public override Task<RoomStatisticsResponse?> GetLargestRoomsAsync(CancellationToken cancellationToken = default) => throw new OperationNotSupportedByHomeserverException();
    public override Task<RoomMessagesResponse?> GetRoomMessagesAsync(string roomId, int? limit = null, string? from = null, string? dir = null, string? filter = null, string? to = null, CancellationToken cancellationToken = default) => throw new OperationNotSupportedByHomeserverException();
    public override Task<PurgeHistoryResponse?> PurgeRoomHistoryAsync(string roomId, PurgeHistoryRequest request, CancellationToken cancellationToken = default) => throw new OperationNotSupportedByHomeserverException();
    public override Task<PurgeHistoryStatusResponse?> GetPurgeHistoryStatusAsync(string purgeId, CancellationToken cancellationToken = default) => throw new OperationNotSupportedByHomeserverException();
    public override Task<DestinationListResponse?> GetFederationDestinationListAsync(string? from, int limit, string direction, CancellationToken cancellationToken = default) => throw new OperationNotSupportedByHomeserverException();
    public override Task ResetFederationConnectionTimeoutAsync(string destination, CancellationToken cancellationToken = default) => throw new OperationNotSupportedByHomeserverException();
    public override Task<EventReportListResponse?> GetEventReportListAsync(int offset, int limit, string direction, EventReportListFilter? filter = null, CancellationToken cancellationToken = default) => throw new OperationNotSupportedByHomeserverException();
    public override Task<EventReportDetailsResponse?> GetEventReportDetailsAsync(string reportId, CancellationToken cancellationToken = default) => throw new OperationNotSupportedByHomeserverException();
    public override Task DeleteEventReportAsync(string reportId, CancellationToken cancellationToken = default) => throw new OperationNotSupportedByHomeserverException();
    public override Task<FetchEventResponse?> FetchEventAsync(string eventId, CancellationToken cancellationToken = default) => throw new OperationNotSupportedByHomeserverException();
    public override Task<EventContextResponse?> GetEventContextAsync(string roomId, string eventId, int limit, CancellationToken cancellationToken = default) => throw new OperationNotSupportedByHomeserverException();
    public override Task<RoomHierarchyResponse?> GetRoomHierarchyAsync(string roomId, string? from, int limit, int maxDepth, CancellationToken cancellationToken = default) => throw new OperationNotSupportedByHomeserverException();
    public override Task<RoomMessageContextResponse?> GetRoomMessageContextAsync(string roomId, string eventId, int limit, CancellationToken cancellationToken = default) => throw new OperationNotSupportedByHomeserverException();
    public override Task<TimestampToEventResponse?> GetEventForTimestampAsync(string roomId, long ts, string dir, CancellationToken cancellationToken = default) => throw new OperationNotSupportedByHomeserverException();
    public override Task<List<RegistrationTokenListResponse.RegistrationToken>> GetRegistrationTokensAsync(CancellationToken cancellationToken = default) => throw new OperationNotSupportedByHomeserverException();
    public override Task<RegistrationTokenListResponse.RegistrationToken?> CreateRegistrationTokenAsync(RegistrationTokenCreateRequest request, CancellationToken cancellationToken = default) => throw new OperationNotSupportedByHomeserverException();
    public override Task UpdateRegistrationTokenAsync(string token, RegistrationTokenUpdateRequest request, CancellationToken cancellationToken = default) => throw new OperationNotSupportedByHomeserverException();
    public override Task DeleteRegistrationTokenAsync(string token, CancellationToken cancellationToken = default) => throw new OperationNotSupportedByHomeserverException();
    public override Task<VersionResponse?> GetSynapseVersionAsync(CancellationToken cancellationToken = default) => throw new OperationNotSupportedByHomeserverException();
    public override Task<MediaMetadataResponse.MediaInfo?> GetMediaMetadataAsync(string serverName, string mediaId, CancellationToken cancellationToken = default) => throw new OperationNotSupportedByHomeserverException();
    public override Task<MediaMetadataResponse.MediaInfo?> GetMediaMetadataAsync(string mxcUri, CancellationToken cancellationToken = default) => throw new OperationNotSupportedByHomeserverException();
    public override Task QuarantineMediaAsync(string serverName, string mediaId, CancellationToken cancellationToken = default) => throw new OperationNotSupportedByHomeserverException();
    public override Task UnquarantineMediaAsync(string serverName, string mediaId, CancellationToken cancellationToken = default) => throw new OperationNotSupportedByHomeserverException();
    public override Task DeleteMediaAsync(string serverName, string mediaId, CancellationToken cancellationToken = default) => throw new OperationNotSupportedByHomeserverException();
    public override Task ProtectMediaAsync(string serverName, string mediaId, CancellationToken cancellationToken = default) => throw new OperationNotSupportedByHomeserverException();
    public override Task UnprotectMediaAsync(string serverName, string mediaId, CancellationToken cancellationToken = default) => throw new OperationNotSupportedByHomeserverException();
    public override Task<PurgeMediaCacheResponse?> PurgeRemoteMediaCacheAsync(long beforeTs, CancellationToken cancellationToken = default) => throw new OperationNotSupportedByHomeserverException();
    public override Task<DeleteMediaResponse?> DeleteLocalMediaAsync(long beforeTs, long sizeGt, bool keepProfiles, CancellationToken cancellationToken = default) => throw new OperationNotSupportedByHomeserverException();
    public override Task<BackgroundUpdatesStatusResponse?> GetBackgroundUpdatesStatusAsync(CancellationToken cancellationToken = default) => throw new OperationNotSupportedByHomeserverException();
    public override Task<BackgroundUpdatesEnabledResponse?> SetBackgroundUpdatesEnabledAsync(bool enabled, CancellationToken cancellationToken = default) => throw new OperationNotSupportedByHomeserverException();
    public override Task StartBackgroundUpdatesJobAsync(string jobName, CancellationToken cancellationToken = default) => throw new OperationNotSupportedByHomeserverException();
}
