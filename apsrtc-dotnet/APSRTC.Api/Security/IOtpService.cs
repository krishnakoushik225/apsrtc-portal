using StackExchange.Redis;
using System.Security.Cryptography;
using System.Text;
namespace APSRTC.Api.Security;
public interface IOtpService
{
    Task<string> GenerateOtpAsync(string email, CancellationToken ct = default);
    Task<bool> ValidateOtpAsync(string email, string otp, CancellationToken ct = default);
}
