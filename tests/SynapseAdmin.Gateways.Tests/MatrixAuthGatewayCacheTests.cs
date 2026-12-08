using Microsoft.Extensions.Caching.Memory;
using SynapseAdmin.Gateways.Infrastructure;
using SynapseAdmin.Gateways.Interfaces;
using SynapseAdmin.Gateways.Models;
using SynapseAdmin.Gateways.Models.Requests;
using SynapseAdmin.Gateways.Models.Responses;
using Xunit;

namespace SynapseAdmin.Gateways.Tests;

/// <summary>How <see cref="MatrixAuthGateway"/> caches and deduplicates the creation of authenticated gateways.</summary>
public class MatrixAuthGatewayCacheTests
{
    [Fact]
    public async Task MatrixAuthGateway_SlowHomeserverCreation_DoesNotBlockDifferentHomeserverKey_AndDeduplicatesSameKey()
    {
        using var cache = new MemoryCache(new MemoryCacheOptions());
        var slowStartedTcs = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var releaseSlowTcs = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);

        var gatewayFactory = new TestableMatrixAuthGateway(cache, async (hsUrl, _, ct) =>
        {
            if (hsUrl.Contains("slow.example.com", StringComparison.OrdinalIgnoreCase))
            {
                slowStartedTcs.TrySetResult();
                await releaseSlowTcs.Task.WaitAsync(ct);
            }

            return new StubMatrixGateway(hsUrl);
        });

        // Start two concurrent requests for the SAME slow key (should deduplicate into 1 creation call)
        var slowTask1 = gatewayFactory.GetAuthenticatedAsync("https://slow.example.com", "token_slow");
        var slowTask2 = gatewayFactory.GetAuthenticatedAsync("https://slow.example.com", "token_slow");

        await slowStartedTcs.Task.WaitAsync(TimeSpan.FromSeconds(5));
        Assert.False(slowTask1.IsCompleted);

        // While slow.example.com is blocked in-flight, fast.example.com must complete without waiting
        var fastGateway = await gatewayFactory
            .GetAuthenticatedAsync("https://fast.example.com", "token_fast")
            .WaitAsync(TimeSpan.FromSeconds(2));

        Assert.Equal("https://fast.example.com", fastGateway.HomeserverUrl);

        // Release the slow creation and verify both callers receive the exact same deduplicated instance
        releaseSlowTcs.TrySetResult();
        var slowGateways = await Task.WhenAll(slowTask1, slowTask2);

        Assert.Same(slowGateways[0], slowGateways[1]);
        Assert.Equal(1, gatewayFactory.GetCreationCount("https://slow.example.com"));
        Assert.Equal(1, gatewayFactory.GetCreationCount("https://fast.example.com"));
    }

    private sealed class TestableMatrixAuthGateway(
        IMemoryCache cache,
        Func<string, string, CancellationToken, Task<IMatrixGateway>> factory) : MatrixAuthGateway(null!, cache)
    {
        private readonly System.Collections.Concurrent.ConcurrentDictionary<string, int> _creationCounts = new(StringComparer.OrdinalIgnoreCase);

        public int GetCreationCount(string homeserverUrl) =>
            _creationCounts.TryGetValue(homeserverUrl, out var count) ? count : 0;

        protected override Task<IMatrixGateway> CreateAuthenticatedGatewayAsync(string homeserverUrl, string accessToken, CancellationToken cancellationToken)
        {
            _creationCounts.AddOrUpdate(homeserverUrl, 1, (_, current) => current + 1);
            return factory(homeserverUrl, accessToken, cancellationToken);
        }
    }

    private sealed class StubMatrixGateway(string homeserverUrl) : IMatrixGateway
    {
        public string UserId => "@admin:example.com";
        public string Username => "admin";
        public string HomeserverUrl => homeserverUrl;
        public string ServerName => "example.com";
        public string AccessToken => "token";
        public string? DeviceId => null;
        public bool SupportsAdminApi => true;
        public string ServerBrand => "Synapse";
        public string ServerVersion => "1.120.0";

        public Task<UserListResponse?> GetUserListAsync(int offset, int limit, string orderBy, string direction, string? searchTerm = null, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<UserListResponse.User?> GetUserDetailsAsync(string userId, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task DeactivateUserAsync(string userId, bool erase, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task QuarantineMediaByUserIdAsync(string userId, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<AccessTokenResponse> LoginAsUserAsync(string userId, TimeSpan expireIn, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<SendServerNoticeResponse?> SendServerNoticeAsync(string userId, object content, string? type = null, string? stateKey = null, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<UserMediaStatisticsResponse?> GetUserMediaStatisticsAsync(int limit = 10, string orderBy = "media_length", string dir = "b", string? searchTerm = null, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<UserListResponse.User?> UpdateUserAsync(string userId, UserUpsertRequest request, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task SetUserSuspendedAsync(string userId, bool suspend, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task SetUserShadowBannedAsync(string userId, bool shadowBanned, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task ResetPasswordAsync(string userId, ResetPasswordRequest request, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<UserMembershipsResponse?> GetUserMembershipsAsync(string userId, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<UserMediaResponse?> GetUserMediaAsync(string userId, int from, int limit, string orderBy = "created_ts", string dir = "b", CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<ExperimentalFeaturesResponse?> GetUserExperimentalFeaturesAsync(string userId, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task SetUserExperimentalFeaturesAsync(string userId, ExperimentalFeaturesRequest request, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<AccountValidityResponse?> RenewAccountValidityAsync(AccountValidityRequest request, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<DeleteMediaResponse?> DeleteUserMediaAsync(string userId, int limit, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<UserDeviceListResponse?> GetUserDevicesAsync(string userId, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task RenameUserDeviceAsync(string userId, string deviceId, DeviceUpdateRequest request, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task DeleteUserDevicesAsync(string userId, DeleteDevicesRequest request, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<UserRedactResponse?> RedactUserEventsAsync(string userId, UserRedactRequest request, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<UserRedactStatusResponse?> GetUserRedactionStatusAsync(string redactId, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<WhoisResponse?> GetUserWhoisAsync(string userId, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<RoomListResponse?> GetRoomListAsync(int offset, int limit, string orderBy, string direction, string? searchTerm = null, bool? publicRooms = null, bool? emptyRooms = null, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<RoomListResponse.Room?> GetRoomDetailsAsync(string roomId, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<RoomMemberListResponse?> GetRoomMembersAsync(string roomId, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<RoomStateResponse?> GetRoomStateAsync(string roomId, string? type = null, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<RoomMediaListResponse?> GetRoomMediaListAsync(string roomId, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<RoomDeleteResponse?> DeleteRoomAsync(string roomId, RoomDeleteRequest request, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<RoomDeleteStatusResponse?> GetRoomDeleteStatusAsync(string deleteId, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<RoomDeleteStatusListResponse?> GetRoomDeleteStatusesAsync(string roomId, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task QuarantineMediaByRoomIdAsync(string roomId, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task BlockRoomAsync(string roomId, bool block, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<RoomBlockStatusResponse?> GetRoomBlockStatusAsync(string roomId, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task MakeRoomAdminAsync(string roomId, string? userId, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<JoinRoomResponse?> JoinUserToRoomAsync(string roomIdOrAlias, string userId, IReadOnlyList<string>? serverNames = null, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<RoomStatisticsResponse?> GetLargestRoomsAsync(CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<RoomMessagesResponse?> GetRoomMessagesAsync(string roomId, int? limit = null, string? from = null, string? dir = null, string? filter = null, string? to = null, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<PurgeHistoryResponse?> PurgeRoomHistoryAsync(string roomId, PurgeHistoryRequest request, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<PurgeHistoryStatusResponse?> GetPurgeHistoryStatusAsync(string purgeId, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<MatrixPublicRoomDirectoryResponse?> GetPublicRoomsAsync(int limit, string? since = null, string? searchTerm = null, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<string?> GetRoomDirectoryVisibilityAsync(string roomId, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task SetRoomDirectoryVisibilityAsync(string roomId, string visibility, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task PutRoomAliasAsync(string roomAlias, string roomId, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task DeleteRoomAliasAsync(string roomAlias, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<List<string>?> GetLocalRoomAliasesAsync(string roomId, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<DestinationListResponse?> GetFederationDestinationListAsync(string? from, int limit, string direction, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task ResetFederationConnectionTimeoutAsync(string destination, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<EventReportListResponse?> GetEventReportListAsync(int offset, int limit, string direction, EventReportListFilter? filter = null, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<EventReportDetailsResponse?> GetEventReportDetailsAsync(string reportId, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task DeleteEventReportAsync(string reportId, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<FetchEventResponse?> FetchEventAsync(string eventId, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<EventContextResponse?> GetEventContextAsync(string roomId, string eventId, int limit, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<RoomHierarchyResponse?> GetRoomHierarchyAsync(string roomId, string? from, int limit, int maxDepth, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<RoomMessageContextResponse?> GetRoomMessageContextAsync(string roomId, string eventId, int limit, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<TimestampToEventResponse?> GetEventForTimestampAsync(string roomId, long ts, string dir, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<List<RegistrationTokenListResponse.RegistrationToken>> GetRegistrationTokensAsync(CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<RegistrationTokenListResponse.RegistrationToken?> CreateRegistrationTokenAsync(RegistrationTokenCreateRequest request, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task UpdateRegistrationTokenAsync(string token, RegistrationTokenUpdateRequest request, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task DeleteRegistrationTokenAsync(string token, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<VersionResponse?> GetSynapseVersionAsync(CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<MediaDownload> OpenMediaAsync(string mxcUri, MediaByteRange? range = null, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<MediaMetadataResponse.MediaInfo?> GetMediaMetadataAsync(string serverName, string mediaId, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<MediaMetadataResponse.MediaInfo?> GetMediaMetadataAsync(string mxcUri, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task QuarantineMediaAsync(string serverName, string mediaId, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task QuarantineMediaAsync(string mxcUri, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task UnquarantineMediaAsync(string serverName, string mediaId, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task UnquarantineMediaAsync(string mxcUri, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task DeleteMediaAsync(string serverName, string mediaId, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task DeleteMediaAsync(string mxcUri, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task ProtectMediaAsync(string serverName, string mediaId, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task ProtectMediaAsync(string mxcUri, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task UnprotectMediaAsync(string serverName, string mediaId, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task UnprotectMediaAsync(string mxcUri, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<PurgeMediaCacheResponse?> PurgeRemoteMediaCacheAsync(long beforeTs, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<DeleteMediaResponse?> DeleteLocalMediaAsync(long beforeTs, long sizeGt, bool keepProfiles, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<BackgroundUpdatesStatusResponse?> GetBackgroundUpdatesStatusAsync(CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<BackgroundUpdatesEnabledResponse?> SetBackgroundUpdatesEnabledAsync(bool enabled, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task StartBackgroundUpdatesJobAsync(string jobName, CancellationToken cancellationToken = default) => throw new NotImplementedException();
    }
}
