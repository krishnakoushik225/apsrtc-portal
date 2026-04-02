using System.IdentityModel.Tokens.Jwt;
using APSRTC.Api.Models;
using APSRTC.Api.Security;
using APSRTC.Api.Services;
using Microsoft.AspNetCore.Mvc;

namespace APSRTC.Api.Controllers;

[ApiController]
[Route("auth")]
public sealed class AuthController : ControllerBase
{
    private readonly IUserService _userService;
    private readonly IJwtTokenService _jwt;
    private readonly ITokenBlacklistService _blacklist;
    private readonly IDutyService _dutyService;

    public AuthController(
        IUserService userService,
        IJwtTokenService jwt,
        ITokenBlacklistService blacklist,
        IDutyService dutyService)
    {
        _userService = userService;
        _jwt = jwt;
        _blacklist = blacklist;
        _dutyService = dutyService;
    }

    [HttpPost("register")]
    public async Task<IActionResult> Register([FromBody] UserRequestDto dto)
    {
        await _userService.CreateUserAsync(dto);
        return Ok("User created successfully!");
    }

    [HttpPost("login")]
    public async Task<IActionResult> Login([FromBody] LoginRequestDto dto)
    {
        var userDto = await _userService.HandleLoginAsync(dto);
        var token = _jwt.GenerateLoginToken(userDto);
        var authResponse = new AuthResponse(token, userDto);

        if (userDto.Category.Equals("ADMIN", StringComparison.OrdinalIgnoreCase))
        {
            return Ok(new { token, user = userDto });
        }

        // Non-admin: mirror Java UserResponse (AuthResponse + DutyResponse)
        var dutyResponse = await _dutyService.AssignDutyAsync(userDto);

        return Ok(new UserResponse(authResponse, dutyResponse));
    }

    [HttpPost("logout")]
    public async Task<IActionResult> Logout()
    {
        var header = Request.Headers["Authorization"].ToString();
        if (!header.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase))
            return BadRequest("No token provided");

        var token = header.Substring("Bearer ".Length);
        var handler = new JwtSecurityTokenHandler();
        JwtSecurityToken? jwtToken;
        try
        {
            jwtToken = handler.ReadJwtToken(token);
        }
        catch
        {
            return BadRequest("Invalid token");
        }

        var expUnix = jwtToken.Claims.FirstOrDefault(c => c.Type == JwtRegisteredClaimNames.Exp)?.Value;
        if (expUnix == null) return Ok("Logged out successfully");

        var exp = DateTimeOffset.FromUnixTimeSeconds(long.Parse(expUnix));
        await _blacklist.BlacklistTokenAsync(token, exp);

        return Ok("Logged out successfully");
    }

    [HttpPost("forgot-password")]
    public async Task<IActionResult> ForgotPassword([FromBody] ForgotPasswordRequestDto dto)
    {
        var (msg, resetToken) = await _userService.ForgotPasswordAsync(dto.Email);
        return Ok(new { message = msg, resetToken });
    }

    [HttpPost("verify-otp")]
    public async Task<IActionResult> VerifyOtp([FromHeader(Name = "Authorization")] string authHeader,
        [FromBody] ValidateOtpRequestDto dto)
    {
        var token = authHeader.Replace("Bearer ", "", StringComparison.OrdinalIgnoreCase);
        var (ok, message, verifiedToken) =
            await _userService.ValidateOtpAsync(token, dto.Otp, "password_reset");

        if (!ok || verifiedToken == null)
            return BadRequest(new { error = message });

        return Ok(new { message, verifiedToken });
    }

    [HttpPost("change-password")]
    public async Task<IActionResult> ChangePassword([FromHeader(Name = "Authorization")] string authHeader,
        [FromBody] ChangePasswordRequestDto dto)
    {
        var token = authHeader.Replace("Bearer ", "", StringComparison.OrdinalIgnoreCase);
        var (ok, message) =
            await _userService.CreateNewPasswordAsync(dto, token, "password_reset_verified");

        if (!ok)
            return BadRequest(message);

        return Ok(message);
    }
}