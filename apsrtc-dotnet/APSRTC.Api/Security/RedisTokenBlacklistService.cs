using System.Security.Cryptography;
using System.Text;
using StackExchange.Redis;

namespace APSRTC.Api.Security;

public sealed class RedisTokenBlacklistService : ITokenBlacklistService
{
    private readonly IDatabase _redis;

    public RedisTokenBlacklistService(IConnectionMultiplexer redis)
    {
        _redis = redis.GetDatabase();
    }

    public async Task<bool> IsTokenBlacklistedAsync(string token, CancellationToken cancellationToken = default)
    {
        var key = BuildKey(token);
        return await _redis.KeyExistsAsync(key);
    }

    public async Task BlacklistTokenAsync(string token, DateTimeOffset expiresAt, CancellationToken cancellationToken = default)
    {
        var ttl = expiresAt - DateTimeOffset.UtcNow;
        if (ttl <= TimeSpan.Zero)
        {
            return;
        }

        var key = BuildKey(token);
        await _redis.StringSetAsync(key, "1", ttl);
    }

    private static string BuildKey(string token)
    {
        var tokenBytes = Encoding.UTF8.GetBytes(token);
        var hash = SHA256.HashData(tokenBytes);
        var hex = Convert.ToHexString(hash);
        return $"apsrtc:token_blacklist:{hex}";
    }
}

