using SynapseAdmin.Gateways.Models.Requests;
using SynapseAdmin.Gateways.Models.Responses;
using SynapseAdmin.Models;

namespace SynapseAdmin.Interfaces;

public interface IMediaService
{
    /// <summary>
    /// Opens a media download, forwarding <paramref name="range"/> to the homeserver. On success the caller owns
    /// the returned <see cref="GatewayMediaDownload"/> and must dispose it.
    /// </summary>
    Task<OperationResult<GatewayMediaDownload>> OpenMediaAsync(string mxc, GatewayMediaByteRange? range = null, CancellationToken token = default);
    Task<OperationResult<GatewayMediaMetadataResponse.MediaInfo>> GetMediaMetadataAsync(string mxc, CancellationToken token = default);
    Task<OperationResult> QuarantineMediaAsync(string mxc, CancellationToken token = default);
    Task<OperationResult> UnquarantineMediaAsync(string mxc, CancellationToken token = default);
    Task<OperationResult> DeleteMediaAsync(string mxc, CancellationToken token = default);
    Task<OperationResult> ProtectMediaAsync(string mxc, CancellationToken token = default);
    Task<OperationResult> UnprotectMediaAsync(string mxc, CancellationToken token = default);
    Task<OperationResult<GatewayPurgeMediaCacheResponse>> PurgeRemoteMediaCacheAsync(long beforeTs, CancellationToken token = default);
    Task<OperationResult<GatewayDeleteMediaResponse>> DeleteLocalMediaAsync(long beforeTs, long sizeGt, bool keepProfiles, CancellationToken token = default);
}
