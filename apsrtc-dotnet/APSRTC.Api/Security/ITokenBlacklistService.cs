namespace APSRTC.Api.Security;

public interface ITokenBlacklistService
{
    Task<bool> IsTokenBlacklistedAsync(string token, CancellationToken cancellationToken = default);
    Task BlacklistTokenAsync(string token, DateTimeOffset expiresAt, CancellationToken cancellationToken = default);
}

