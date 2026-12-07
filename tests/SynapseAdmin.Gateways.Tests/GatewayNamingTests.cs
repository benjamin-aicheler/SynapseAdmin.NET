using System.Reflection;
using System.Runtime.CompilerServices;
using SynapseAdmin.Infrastructure.Gateways;
using Xunit;

namespace SynapseAdmin.Tests;

/// <summary>
/// The gateway's own namespaces and type names (#643): every gateway type lives under <c>SynapseAdmin.Gateways</c>,
/// every wire DTO's name starts with <c>Gateway</c>, and no public gateway type has the name of a public Matrix SDK type.
/// The pending lists name what the integration branch hasn't moved or renamed yet. A phase that moves or renames
/// something removes those entries in the same commit, so each test fails if a phase does more or less than its list says.
/// </summary>
public class GatewayNamingTests
{
    private static readonly Assembly Gateway = typeof(MatrixAuthGateway).Assembly;

    private static readonly string[] SdkAssemblies = ["LibMatrix", "LibMatrix.EventTypes", "ArcaneLibs"];

    private static readonly string[] PendingNamespaces =
    [
        "SynapseAdmin.Extensions",
        "SynapseAdmin.Infrastructure.Gateways",
        "SynapseAdmin.Infrastructure.Helpers",
        "SynapseAdmin.Infrastructure.Serialization",
        "SynapseAdmin.Interfaces",
        "SynapseAdmin.Interfaces.Gateways",
        "SynapseAdmin.Models",
        "SynapseAdmin.Models.Requests",
        "SynapseAdmin.Models.Responses",
    ];

    private static readonly string[] PendingDtoNames =
    [
        "EventReportListFilter",
        "HomeserverEndpoints",
        "LoginResponse",
        "MatrixEventResponse",
        "MatrixPublicRoomDirectoryResult",
        "MatrixRoomInviteRequest",
        "MediaByteRange",
        "MediaDownload",
        "MediaDownloadStatus",
        "RoomStatisticsResponse",
        "SendServerNoticeRequest",
        "SendServerNoticeResponse",
        "SynapseAdminAccountValidityRequest",
        "SynapseAdminAccountValidityResponse",
        "SynapseAdminBackgroundUpdatesEnabledResponse",
        "SynapseAdminBackgroundUpdatesStatusResponse",
        "SynapseAdminDeleteDevicesRequest",
        "SynapseAdminDeleteMediaResponse",
        "SynapseAdminDestinationListResult",
        "SynapseAdminDestinationListResultDestination",
        "SynapseAdminDeviceUpdateRequest",
        "SynapseAdminEvent",
        "SynapseAdminEventContextResponse",
        "SynapseAdminEventReportDetailsResponse",
        "SynapseAdminEventReportListResult",
        "SynapseAdminEventReportListResultReport",
        "SynapseAdminExperimentalFeaturesRequest",
        "SynapseAdminExperimentalFeaturesResponse",
        "SynapseAdminFetchEventResponse",
        "SynapseAdminJoinRoomRequest",
        "SynapseAdminJoinRoomResponse",
        "SynapseAdminLoginAsUserRequest",
        "SynapseAdminMakeRoomAdminRequest",
        "SynapseAdminMediaMetadataResponse",
        "SynapseAdminPurgeHistoryRequest",
        "SynapseAdminPurgeHistoryResponse",
        "SynapseAdminPurgeHistoryStatusResponse",
        "SynapseAdminPurgeMediaCacheResponse",
        "SynapseAdminRegistrationTokenCreateRequest",
        "SynapseAdminRegistrationTokenListResult",
        "SynapseAdminRegistrationTokenListResultToken",
        "SynapseAdminRegistrationTokenUpdateRequest",
        "SynapseAdminResetPasswordRequest",
        "SynapseAdminRoomBlockStatusResponse",
        "SynapseAdminRoomDeleteRequest",
        "SynapseAdminRoomDeleteResponse",
        "SynapseAdminRoomDeleteStatusListResponse",
        "SynapseAdminRoomDeleteStatusResponse",
        "SynapseAdminRoomHierarchyResponse",
        "SynapseAdminRoomHierarchyRoom",
        "SynapseAdminRoomListResult",
        "SynapseAdminRoomListResultRoom",
        "SynapseAdminRoomMediaListResult",
        "SynapseAdminRoomMemberListResult",
        "SynapseAdminRoomMessageContextResponse",
        "SynapseAdminRoomMessagesResponse",
        "SynapseAdminRoomStateResult",
        "SynapseAdminSpaceChildEvent",
        "SynapseAdminTimestampToEventResponse",
        "SynapseAdminUserDevice",
        "SynapseAdminUserDeviceListResult",
        "SynapseAdminUserListResult",
        "SynapseAdminUserListResultUser",
        "SynapseAdminUserMediaResult",
        "SynapseAdminUserMembershipsResponse",
        "SynapseAdminUserRedactRequest",
        "SynapseAdminUserRedactResponse",
        "SynapseAdminUserRedactStatusResponse",
        "SynapseAdminUserUpsertRequest",
        "SynapseAdminWhoisResponse",
        "SynapseVersionResponse",
        "UserMediaStatisticsResponse",
    ];

    private static readonly string[] PendingSdkClashes =
    [
        "LoginResponse",
        "MatrixEventResponse",
        "SynapseAdminDestinationListResult",
        "SynapseAdminEventReportListResult",
        "SynapseAdminRegistrationTokenCreateRequest",
        "SynapseAdminRegistrationTokenListResult",
        "SynapseAdminRegistrationTokenUpdateRequest",
        "SynapseAdminRoomDeleteRequest",
        "SynapseAdminRoomDeleteResponse",
        "SynapseAdminRoomListResult",
        "SynapseAdminRoomMediaListResult",
        "SynapseAdminRoomMemberListResult",
        "SynapseAdminRoomStateResult",
        "SynapseAdminUserListResult",
        "SynapseAdminUserMediaResult",
    ];

    /// <summary>No gateway type is in a namespace of the app's: every one is under <c>SynapseAdmin.Gateways</c>.</summary>
    [Fact]
    public void EveryType_LivesUnderSynapseAdminGateways()
    {
        var outside = Gateway.GetTypes()
            .Where(t => !t.IsNested && !t.IsDefined(typeof(CompilerGeneratedAttribute), inherit: false))
            .Select(t => t.Namespace)
            .OfType<string>()
            .Where(ns => (ns == "SynapseAdmin" || ns.StartsWith("SynapseAdmin.", StringComparison.Ordinal))
                && ns != "SynapseAdmin.Gateways" && !ns.StartsWith("SynapseAdmin.Gateways.", StringComparison.Ordinal))
            .Distinct()
            .Order(StringComparer.Ordinal);

        Assert.Equal(PendingNamespaces.Order(StringComparer.Ordinal), outside);
    }

    /// <summary>
    /// Every public top-level type in the gateway's <c>Models.Requests</c> and <c>Models.Responses</c> namespaces starts
    /// with <c>Gateway</c>, and no nested one starts with <c>Synapse</c>.
    /// </summary>
    [Fact]
    public void EveryDto_IsNamedForTheGateway()
    {
        var misnamed = Gateway.GetExportedTypes()
            .Where(t => t.Namespace is { } ns
                && (ns.EndsWith(".Models.Requests", StringComparison.Ordinal) || ns.EndsWith(".Models.Responses", StringComparison.Ordinal)))
            .Where(t => t.IsNested ? t.Name.StartsWith("Synapse", StringComparison.Ordinal) : !t.Name.StartsWith("Gateway", StringComparison.Ordinal))
            .Select(t => t.Name)
            .Order(StringComparer.Ordinal);

        Assert.Equal(PendingDtoNames.Order(StringComparer.Ordinal), misnamed);
    }

    /// <summary>
    /// No public top-level gateway type has the simple name of a public top-level type in <c>LibMatrix</c>,
    /// <c>LibMatrix.EventTypes</c> or <c>ArcaneLibs</c>, so importing an SDK namespace in the gateway can't make a name
    /// ambiguous or bind the SDK's type instead of the gateway's.
    /// </summary>
    [Fact]
    public void NoPublicType_SharesANameWithTheSdk()
    {
        var sdkNames = SdkAssemblies
            .Select(Assembly.Load)
            .SelectMany(assembly => assembly.GetExportedTypes())
            .Where(t => !t.IsNested)
            .Select(t => t.Name)
            .ToHashSet(StringComparer.Ordinal);

        var clashes = Gateway.GetExportedTypes()
            .Where(t => !t.IsNested && sdkNames.Contains(t.Name))
            .Select(t => t.Name)
            .Order(StringComparer.Ordinal);

        Assert.Equal(PendingSdkClashes.Order(StringComparer.Ordinal), clashes);
    }
}
