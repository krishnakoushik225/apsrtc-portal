using StackExchange.Redis;
using System.Security.Cryptography;
using System.Text;
namespace APSRTC.Api.Security;

public sealed class RedisOtpService : IOtpService
{
    private readonly IDatabase _redis;
    public RedisOtpService(IConnectionMultiplexer mux)
    {
        _redis = mux.GetDatabase();
    }
    public async Task<string> GenerateOtpAsync(string email, CancellationToken ct = default)
    {
        var otp = RandomNumberGenerator.GetInt32(100000, 999999).ToString();
        var key = BuildKey(email);
        await _redis.StringSetAsync(key, otp, TimeSpan.FromMinutes(10));
        return otp;
    }
    public async Task<bool> ValidateOtpAsync(string email, string otp, CancellationToken ct = default)
    {
        var key = BuildKey(email);
        var stored = await _redis.StringGetAsync(key);
        if (!stored.HasValue || stored.ToString() != otp)
        {
            return false;
        }
        await _redis.KeyDeleteAsync(key);
        return true;
    }
    private static string BuildKey(string email)
        => $"apsrtc:otp:{email.ToLowerInvariant()}";
}