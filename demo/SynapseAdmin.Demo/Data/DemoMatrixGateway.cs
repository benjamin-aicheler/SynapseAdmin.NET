using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using SynapseAdmin.Gateways.Infrastructure.Helpers;
using SynapseAdmin.Gateways.Interfaces;
using SynapseAdmin.Gateways.Models.Requests;
using SynapseAdmin.Gateways.Models.Responses;

namespace SynapseAdmin.Demo.Data;

/// <summary>
/// Answers the app's reads from <see cref="SampleData"/>. The static demo never changes anything, so every write throws.
/// </summary>
internal sealed class DemoMatrixGateway : IMatrixGateway
{
    private readonly SampleData _data = new();

    public string UserId => SampleData.AdminId;
    public string Username => "admin";
    public string HomeserverUrl => SampleData.HomeserverUrl;
    public string ServerName => SampleData.ServerName;
    public string AccessToken => SampleData.AccessToken;
    public string? DeviceId => SampleData.AdminDeviceId;
    public bool SupportsAdminApi => true;
    public string ServerBrand => "Synapse";
    public string ServerVersion => "1.167.0";

    // --- Users ---

    public Task<UserListResponse?> GetUserListAsync(int offset, int limit, string orderBy, string direction, string? searchTerm = null, CancellationToken cancellationToken = default)
    {
        var sorted = orderBy switch
        {
            "creation_ts" => _data.Users.OrderBy(u => u.CreationTs),
            "displayname" => _data.Users.OrderBy(u => u.DisplayName, StringComparer.Ordinal),
            "last_seen_ts" => _data.Users.OrderBy(u => u.LastSeenTs),
            _ => _data.Users.OrderBy(u => u.Name, StringComparer.Ordinal)
        };
        var users = direction == "b" ? sorted.Reverse() : sorted;
        return Read(new UserListResponse { Offset = offset, Total = _data.Users.Count, Users = users.Skip(offset).Take(limit).ToList() });
    }

    public Task<UserListResponse.User?> GetUserDetailsAsync(string userId, CancellationToken cancellationToken = default)
    {
        var user = _data.Users.Find(u => u.Name == userId);
        if (user == null) return Task.FromResult<UserListResponse.User?>(null);
        // A copy, because creation_ts is in seconds here and in milliseconds in the list, as in Synapse.
        var copy = JsonSerializer.Deserialize<UserListResponse.User>(JsonSerializer.Serialize(user))!;
        copy.CreationTs /= 1000;
        return Read(copy);
    }

    public Task<UserMediaStatisticsResponse?> GetUserMediaStatisticsAsync(int limit = 10, string orderBy = "media_length", string dir = "b", string? searchTerm = null, CancellationToken cancellationToken = default)
    {
        var all = _data.Media.Where(m => m.UserId != null && (searchTerm == null || m.UserId.Contains(searchTerm, StringComparison.OrdinalIgnoreCase)))
            .GroupBy(m => m.UserId!)
            .Select(g => new UserMediaStatisticsResponse.UserMediaStatistic
            {
                UserId = g.Key,
                DisplayName = _data.Users.Find(u => u.Name == g.Key)?.DisplayName,
                MediaCount = g.Count(),
                MediaLength = g.Sum(m => m.Size)
            })
            .OrderByDescending(s => s.MediaLength).ToList();
        return Read(new UserMediaStatisticsResponse { Users = all.Take(limit).ToList(), Total = all.Count });
    }

    public Task<UserMembershipsResponse?> GetUserMembershipsAsync(string userId, CancellationToken cancellationToken = default) =>
        Read(new UserMembershipsResponse { Memberships = _data.Rooms.Where(r => r.Members.Contains(userId)).ToDictionary(r => r.RoomId, _ => "join") });

    public Task<UserMediaResponse?> GetUserMediaAsync(string userId, int from, int limit, string orderBy = "created_ts", string dir = "b", CancellationToken cancellationToken = default)
    {
        var media = _data.Media.Where(m => m.UserId == userId).OrderByDescending(m => m.CreatedTs).ToList();
        return Read(new UserMediaResponse
        {
            Total = media.Count,
            Media = media.Skip(from).Take(limit).Select(m => new UserMediaResponse.MediaInfo
            {
                MediaId = m.Id,
                UploadName = m.Name,
                MediaType = m.Type,
                MediaLength = m.Size,
                CreatedTimestamp = m.CreatedTs,
                QuarantinedBy = m.QuarantinedBy,
                SafeFromQuarantine = m.Protected
            }).ToList()
        });
    }

    public Task<ExperimentalFeaturesResponse?> GetUserExperimentalFeaturesAsync(string userId, CancellationToken cancellationToken = default) =>
        Read(new ExperimentalFeaturesResponse { Features = new() { ["msc3026"] = false, ["msc3881"] = true } });

    public Task<UserDeviceListResponse?> GetUserDevicesAsync(string userId, CancellationToken cancellationToken = default) => Read(_data.DevicesOf(userId));

    public Task<WhoisResponse?> GetUserWhoisAsync(string userId, CancellationToken cancellationToken = default) => Read(new WhoisResponse
    {
        UserId = userId,
        Devices = new()
        {
            [""] = new WhoisResponse.WhoisDevice
            {
                Sessions =
                [
                    new()
                    {
                        Connections = _data.DevicesOf(userId).Devices
                            .Select(d => new WhoisResponse.WhoisConnection { Ip = d.LastSeenIp, LastSeen = d.LastSeenTs, UserAgent = d.LastSeenUserAgent }).ToList()
                    }
                ]
            }
        }
    });

    public Task<UserRedactStatusResponse?> GetUserRedactionStatusAsync(string redactId, CancellationToken cancellationToken = default) => None<UserRedactStatusResponse>();

    // --- Rooms ---

    public Task<RoomListResponse?> GetRoomListAsync(int offset, int limit, string orderBy, string direction, string? searchTerm = null, bool? publicRooms = null, bool? emptyRooms = null, CancellationToken cancellationToken = default)
    {
        var sorted = orderBy switch
        {
            "joined_members" => _data.Rooms.OrderBy(r => r.Members.Count),
            "creator" => _data.Rooms.OrderBy(r => r.Members[0], StringComparer.Ordinal),
            _ => _data.Rooms.OrderBy(r => r.Name, StringComparer.Ordinal)
        };
        var descending = direction == "b" != RoomSortKeys.IsLargestFirst(orderBy);
        var rooms = descending ? sorted.Reverse() : sorted;
        return Read(new RoomListResponse { Offset = offset, TotalRooms = _data.Rooms.Count, Rooms = rooms.Skip(offset).Take(limit).Select(ToRoom).ToList() });
    }

    public Task<RoomListResponse.Room?> GetRoomDetailsAsync(string roomId, CancellationToken cancellationToken = default) =>
        Task.FromResult(Find(roomId) is { } room ? ToRoom(room) : null);

    public Task<RoomMemberListResponse?> GetRoomMembersAsync(string roomId, CancellationToken cancellationToken = default) =>
        Read(new RoomMemberListResponse { Members = Find(roomId)?.Members ?? [], Total = Find(roomId)?.Members.Count ?? 0 });

    public Task<RoomStateResponse?> GetRoomStateAsync(string roomId, string? type = null, CancellationToken cancellationToken = default) =>
        Read(new RoomStateResponse { Events = Find(roomId)?.State.Where(e => type == null || e.Type == type).ToList() ?? [] });

    public Task<RoomMediaListResponse?> GetRoomMediaListAsync(string roomId, CancellationToken cancellationToken = default)
    {
        var media = _data.Media.Where(m => m.Room.RoomId == roomId).ToList();
        return Read(new RoomMediaListResponse
        {
            Local = media.Where(m => m.Origin == ServerName).Select(m => m.Mxc).ToList(),
            Remote = media.Where(m => m.Origin != ServerName).Select(m => m.Mxc).ToList()
        });
    }

    public Task<RoomDeleteStatusResponse?> GetRoomDeleteStatusAsync(string deleteId, CancellationToken cancellationToken = default) => None<RoomDeleteStatusResponse>();
    public Task<RoomDeleteStatusListResponse?> GetRoomDeleteStatusesAsync(string roomId, CancellationToken cancellationToken = default) => None<RoomDeleteStatusListResponse>();

    public Task<RoomBlockStatusResponse?> GetRoomBlockStatusAsync(string roomId, CancellationToken cancellationToken = default) =>
        Read(new RoomBlockStatusResponse { Block = Find(roomId)?.BlockedBy != null, UserId = Find(roomId)?.BlockedBy });

    public Task<RoomStatisticsResponse?> GetLargestRoomsAsync(CancellationToken cancellationToken = default) => Read(new RoomStatisticsResponse
    {
        Rooms = _data.Rooms.OrderByDescending(r => r.Members.Count).Take(10)
            .Select(r => new RoomStatisticsResponse.RoomStatistic { RoomId = r.RoomId, EstimatedSize = r.Members.Count * 3_271_440L + r.Key.Length * 91_200L }).ToList()
    });

    public Task<RoomMessagesResponse?> GetRoomMessagesAsync(string roomId, int? limit = null, string? from = null, string? dir = null, string? filter = null, string? to = null, CancellationToken cancellationToken = default) =>
        Read(new RoomMessagesResponse { Chunk = Find(roomId)?.Messages.AsEnumerable().Reverse().Select(SampleData.ToRoomEvent).ToList() ?? [] });

    public Task<PurgeHistoryStatusResponse?> GetPurgeHistoryStatusAsync(string purgeId, CancellationToken cancellationToken = default) => None<PurgeHistoryStatusResponse>();

    public Task<MatrixPublicRoomDirectoryResponse?> GetPublicRoomsAsync(int limit, string? since = null, string? searchTerm = null, CancellationToken cancellationToken = default)
    {
        var rooms = _data.Rooms.Where(r => r.Public && r.BlockedBy == null).OrderByDescending(r => r.Members.Count).ToList();
        return Read(new MatrixPublicRoomDirectoryResponse
        {
            TotalRoomCountEstimate = rooms.Count,
            Chunk = rooms.Select(r => new MatrixPublicRoomDirectoryResponse.PublicRoomListItem
            {
                RoomId = r.RoomId,
                Name = r.Name,
                CanonicalAlias = r.Alias,
                Topic = r.Topic,
                JoinRule = r.JoinRule,
                NumJoinedMembers = r.Members.Count
            }).ToList()
        });
    }

    public Task<string?> GetRoomDirectoryVisibilityAsync(string roomId, CancellationToken cancellationToken = default) =>
        Task.FromResult<string?>(Find(roomId)?.Public == true ? "public" : "private");

    public Task<List<string>?> GetLocalRoomAliasesAsync(string roomId, CancellationToken cancellationToken = default) =>
        Task.FromResult<List<string>?>(Find(roomId) is { } room ? [room.Alias] : []);

    public Task<RoomHierarchyResponse?> GetRoomHierarchyAsync(string roomId, string? from, int limit, int maxDepth, CancellationToken cancellationToken = default)
    {
        if (Find(roomId) is not { } space) return None<RoomHierarchyResponse>();
        return Read(new RoomHierarchyResponse
        {
            Rooms = new[] { space }.Concat(space.Children.Select(key => _data.Rooms.First(r => r.Key == key))).Select(r => new RoomHierarchyRoom
            {
                RoomId = r.RoomId,
                Name = r.Name,
                CanonicalAlias = r.Alias,
                NumJoinedMembers = r.Members.Count,
                JoinRule = r.JoinRule,
                RoomType = r.IsSpace ? "m.space" : null,
                ChildrenState = r.State.Where(e => e.Type == "m.space.child").Select(e => new SpaceChildEvent
                {
                    Type = e.Type,
                    StateKey = e.StateKey!,
                    Content = JsonSerializer.SerializeToElement(e.RawContent)
                }).ToList()
            }).ToList()
        });
    }

    // --- Events and reports ---

    public Task<EventReportListResponse?> GetEventReportListAsync(int offset, int limit, string direction, EventReportListFilter? filter = null, CancellationToken cancellationToken = default) => Read(new EventReportListResponse
    {
        Total = _data.Reports.Count,
        Reports = _data.Reports.Skip(offset).Take(limit).Select(r => new EventReportListResponse.Report
        {
            Id = r.Id,
            EventId = r.EventId,
            Reason = r.Reason,
            Score = r.Score,
            ReceivedTs = r.ReceivedTs,
            CanonicalAlias = r.CanonicalAlias,
            RoomId = r.RoomId,
            Name = r.Name,
            Sender = r.Sender!,
            UserId = r.UserId
        }).ToList()
    });

    public Task<EventReportDetailsResponse?> GetEventReportDetailsAsync(string reportId, CancellationToken cancellationToken = default) =>
        Task.FromResult(_data.Reports.Find(r => r.Id == reportId));

    public Task<FetchEventResponse?> FetchEventAsync(string eventId, CancellationToken cancellationToken = default) =>
        FindEvent(eventId) is var (_, index, room) ? Read(new FetchEventResponse { Event = Copy(room.Messages[index]) }) : None<FetchEventResponse>();

    public Task<EventContextResponse?> GetEventContextAsync(string roomId, string eventId, int limit, CancellationToken cancellationToken = default)
    {
        if (FindEvent(eventId) is not var (_, index, room)) return None<EventContextResponse>();
        return Read(new EventContextResponse
        {
            EventsBefore = room.Messages.Take(index).Reverse().Select(Copy).ToList(),
            Event = Copy(room.Messages[index]),
            EventsAfter = room.Messages.Skip(index + 1).Select(Copy).ToList()
        });
    }

    public Task<RoomMessageContextResponse?> GetRoomMessageContextAsync(string roomId, string eventId, int limit, CancellationToken cancellationToken = default) => None<RoomMessageContextResponse>();
    public Task<TimestampToEventResponse?> GetEventForTimestampAsync(string roomId, long ts, string dir, CancellationToken cancellationToken = default) => None<TimestampToEventResponse>();

    // --- Server ---

    public Task<DestinationListResponse?> GetFederationDestinationListAsync(string? from, int limit, string direction, CancellationToken cancellationToken = default) =>
        Read(new DestinationListResponse { Destinations = _data.Destinations, Total = _data.Destinations.Count });

    public Task<List<RegistrationTokenListResponse.RegistrationToken>> GetRegistrationTokensAsync(CancellationToken cancellationToken = default) => Task.FromResult(_data.Tokens);

    public Task<VersionResponse?> GetSynapseVersionAsync(CancellationToken cancellationToken = default) => Read(new VersionResponse { ServerVersion = ServerVersion });

    public Task<BackgroundUpdatesStatusResponse?> GetBackgroundUpdatesStatusAsync(CancellationToken cancellationToken = default) => Read(new BackgroundUpdatesStatusResponse
    {
        Enabled = true,
        CurrentUpdates = new()
        {
            ["main"] = new() { Name = "populate_stats_process_rooms", TotalItemCount = 18_400, TotalDurationMs = 92_350.5, AverageItemsPerMs = 0.199 }
        }
    });

    // --- Media ---

    public Task<MediaDownload> OpenMediaAsync(string mxcUri, MediaByteRange? range = null, CancellationToken cancellationToken = default)
    {
        var bytes = Encoding.UTF8.GetBytes(SampleImages.Create(mxcUri[(mxcUri.LastIndexOf('/') + 1)..]));
        return Task.FromResult(new MediaDownload { Status = MediaDownloadStatus.Full, Content = new MemoryStream(bytes), ContentLength = bytes.Length });
    }

    public Task<MediaMetadataResponse.MediaInfo?> GetMediaMetadataAsync(string serverName, string mediaId, CancellationToken cancellationToken = default) =>
        GetMediaMetadataAsync($"mxc://{serverName}/{mediaId}", cancellationToken);

    public Task<MediaMetadataResponse.MediaInfo?> GetMediaMetadataAsync(string mxcUri, CancellationToken cancellationToken = default)
    {
        var media = _data.Media.Find(m => m.Mxc == mxcUri);
        return Task.FromResult(media == null ? null : new MediaMetadataResponse.MediaInfo
        {
            MediaOrigin = media.Origin,
            MediaId = media.Id,
            UserId = media.UserId,
            MediaType = media.Type,
            MediaLength = media.Size,
            UploadName = media.Name,
            CreatedTimestamp = media.CreatedTs,
            QuarantinedBy = media.QuarantinedBy,
            SafeFromQuarantine = media.Protected
        });
    }

    // --- Writes: the demo never sends one ---

    public Task DeactivateUserAsync(string userId, bool erase, CancellationToken cancellationToken = default) => throw ReadOnly();
    public Task QuarantineMediaByUserIdAsync(string userId, CancellationToken cancellationToken = default) => throw ReadOnly();
    public Task<AccessTokenResponse> LoginAsUserAsync(string userId, TimeSpan expireIn, CancellationToken cancellationToken = default) => throw ReadOnly();
    public Task<SendServerNoticeResponse?> SendServerNoticeAsync(string userId, object content, string? type = null, string? stateKey = null, CancellationToken cancellationToken = default) => throw ReadOnly();
    public Task<UserListResponse.User?> UpdateUserAsync(string userId, UserUpsertRequest request, CancellationToken cancellationToken = default) => throw ReadOnly();
    public Task SetUserSuspendedAsync(string userId, bool suspend, CancellationToken cancellationToken = default) => throw ReadOnly();
    public Task SetUserShadowBannedAsync(string userId, bool shadowBanned, CancellationToken cancellationToken = default) => throw ReadOnly();
    public Task ResetPasswordAsync(string userId, ResetPasswordRequest request, CancellationToken cancellationToken = default) => throw ReadOnly();
    public Task<DeleteMediaResponse?> DeleteUserMediaAsync(string userId, int limit, CancellationToken cancellationToken = default) => throw ReadOnly();
    public Task SetUserExperimentalFeaturesAsync(string userId, ExperimentalFeaturesRequest request, CancellationToken cancellationToken = default) => throw ReadOnly();
    public Task<AccountValidityResponse?> RenewAccountValidityAsync(AccountValidityRequest request, CancellationToken cancellationToken = default) => throw ReadOnly();
    public Task RenameUserDeviceAsync(string userId, string deviceId, DeviceUpdateRequest request, CancellationToken cancellationToken = default) => throw ReadOnly();
    public Task DeleteUserDevicesAsync(string userId, DeleteDevicesRequest request, CancellationToken cancellationToken = default) => throw ReadOnly();
    public Task<UserRedactResponse?> RedactUserEventsAsync(string userId, UserRedactRequest request, CancellationToken cancellationToken = default) => throw ReadOnly();
    public Task<RoomDeleteResponse?> DeleteRoomAsync(string roomId, RoomDeleteRequest request, CancellationToken cancellationToken = default) => throw ReadOnly();
    public Task QuarantineMediaByRoomIdAsync(string roomId, CancellationToken cancellationToken = default) => throw ReadOnly();
    public Task BlockRoomAsync(string roomId, bool block, CancellationToken cancellationToken = default) => throw ReadOnly();
    public Task MakeRoomAdminAsync(string roomId, string? userId, CancellationToken cancellationToken = default) => throw ReadOnly();
    public Task<JoinRoomResponse?> JoinUserToRoomAsync(string roomIdOrAlias, string userId, IReadOnlyList<string>? serverNames = null, CancellationToken cancellationToken = default) => throw ReadOnly();
    public Task<PurgeHistoryResponse?> PurgeRoomHistoryAsync(string roomId, PurgeHistoryRequest request, CancellationToken cancellationToken = default) => throw ReadOnly();
    public Task SetRoomDirectoryVisibilityAsync(string roomId, string visibility, CancellationToken cancellationToken = default) => throw ReadOnly();
    public Task PutRoomAliasAsync(string roomAlias, string roomId, CancellationToken cancellationToken = default) => throw ReadOnly();
    public Task DeleteRoomAliasAsync(string roomAlias, CancellationToken cancellationToken = default) => throw ReadOnly();
    public Task ResetFederationConnectionTimeoutAsync(string destination, CancellationToken cancellationToken = default) => throw ReadOnly();
    public Task DeleteEventReportAsync(string reportId, CancellationToken cancellationToken = default) => throw ReadOnly();
    public Task<RegistrationTokenListResponse.RegistrationToken?> CreateRegistrationTokenAsync(RegistrationTokenCreateRequest request, CancellationToken cancellationToken = default) => throw ReadOnly();
    public Task UpdateRegistrationTokenAsync(string token, RegistrationTokenUpdateRequest request, CancellationToken cancellationToken = default) => throw ReadOnly();
    public Task DeleteRegistrationTokenAsync(string token, CancellationToken cancellationToken = default) => throw ReadOnly();
    public Task QuarantineMediaAsync(string serverName, string mediaId, CancellationToken cancellationToken = default) => throw ReadOnly();
    public Task QuarantineMediaAsync(string mxcUri, CancellationToken cancellationToken = default) => throw ReadOnly();
    public Task UnquarantineMediaAsync(string serverName, string mediaId, CancellationToken cancellationToken = default) => throw ReadOnly();
    public Task UnquarantineMediaAsync(string mxcUri, CancellationToken cancellationToken = default) => throw ReadOnly();
    public Task DeleteMediaAsync(string serverName, string mediaId, CancellationToken cancellationToken = default) => throw ReadOnly();
    public Task DeleteMediaAsync(string mxcUri, CancellationToken cancellationToken = default) => throw ReadOnly();
    public Task ProtectMediaAsync(string serverName, string mediaId, CancellationToken cancellationToken = default) => throw ReadOnly();
    public Task ProtectMediaAsync(string mxcUri, CancellationToken cancellationToken = default) => throw ReadOnly();
    public Task UnprotectMediaAsync(string serverName, string mediaId, CancellationToken cancellationToken = default) => throw ReadOnly();
    public Task UnprotectMediaAsync(string mxcUri, CancellationToken cancellationToken = default) => throw ReadOnly();
    public Task<PurgeMediaCacheResponse?> PurgeRemoteMediaCacheAsync(long beforeTs, CancellationToken cancellationToken = default) => throw ReadOnly();
    public Task<DeleteMediaResponse?> DeleteLocalMediaAsync(long beforeTs, long sizeGt, bool keepProfiles, CancellationToken cancellationToken = default) => throw ReadOnly();
    public Task<BackgroundUpdatesEnabledResponse?> SetBackgroundUpdatesEnabledAsync(bool enabled, CancellationToken cancellationToken = default) => throw ReadOnly();
    public Task StartBackgroundUpdatesJobAsync(string jobName, CancellationToken cancellationToken = default) => throw ReadOnly();

    private static InvalidOperationException ReadOnly() => new("The demo's sample data is read-only.");

    private static Task<T?> Read<T>(T value) where T : class => Task.FromResult<T?>(value);

    private static Task<T?> None<T>() where T : class => Task.FromResult<T?>(null);

    private static JsonObject Copy(JsonObject source) => source.DeepClone().AsObject();

    private SampleRoom? Find(string roomId) => _data.Rooms.Find(r => r.RoomId == roomId);

    private (string EventId, int Index, SampleRoom Room)? FindEvent(string eventId)
    {
        foreach (var room in _data.Rooms)
        {
            var index = room.Messages.FindIndex(m => (string?)m["event_id"] == eventId);
            if (index >= 0) return (eventId, index, room);
        }
        return null;
    }

    private static RoomListResponse.Room ToRoom(SampleRoom room) => new()
    {
        RoomId = room.RoomId,
        Name = room.Name,
        CanonicalAlias = room.Alias,
        JoinedMembers = room.Members.Count,
        JoinedLocalMembers = room.Members.Count(m => m.EndsWith($":{SampleData.ServerName}", StringComparison.Ordinal)),
        Version = "11",
        Creator = room.Members[0],
        Encryption = room.Encrypted ? "m.megolm.v1.aes-sha2" : null,
        Federatable = true,
        Public = room.Public,
        JoinRules = room.JoinRule,
        GuestAccess = "forbidden",
        HistoryVisibility = "shared",
        StateEvents = room.State.Count,
        AvatarUrl = $"mxc://{SampleData.ServerName}/avatar-{room.Key}",
        RoomType = room.IsSpace ? "m.space" : null
    };
}
