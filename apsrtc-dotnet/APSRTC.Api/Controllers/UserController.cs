using APSRTC.Api.Models;
using APSRTC.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace APSRTC.Api.Controllers;

[ApiController]
[Route("user")]
[Authorize]
public sealed class UserController : ControllerBase
{
    private readonly IUserService _userService;
    private readonly ILeaveService _leaveService;

    public UserController(IUserService userService, ILeaveService leaveService)
    {
        _userService = userService;
        _leaveService = leaveService;
    }

    [HttpPut("change-password")]
    public async Task<ActionResult<UserResponseDto>> ChangePassword([FromBody] UpdatePasswordDto dto)
    {
        var userId = User.Identity?.Name;
        if (string.IsNullOrWhiteSpace(userId))
            return Unauthorized();

        var response = await _userService.UpdatePasswordAsync(dto, userId);
        return Ok(response);
    }

    [HttpPost("leave-request")]
    public async Task<IActionResult> LeaveRequest([FromBody] Data.Entities.Leave dto)
    {
        var (statusCode, body) = await _leaveService.HandleLeaveRequestAsync(dto);
        if (statusCode == 200)
            return Ok(body);
        return BadRequest(body);
    }

    [HttpGet("{id}/current-duty")]
    public async Task<ActionResult<DutyResponseDto>> GetCurrentDuty(string id)
    {
        var dto = await _userService.GetCurrentDutyAsync(id);
        return Ok(dto);
    }

    [HttpGet("{id}/previous-duty")]
    public async Task<ActionResult<DutyResponseDto>> GetPreviousDuty(string id)
    {
        var dto = await _userService.GetPreviousDutyAsync(id);
        return Ok(dto);
    }
}