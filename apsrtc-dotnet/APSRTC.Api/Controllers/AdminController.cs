using APSRTC.Api.Data.Entities;
using APSRTC.Api.Models;
using APSRTC.Api.Services;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace APSRTC.Api.Controllers;

[ApiController]
[Route("admin")]
[Authorize(Roles = "ADMIN")]
public sealed class AdminController : ControllerBase
{
    private readonly IAdminService _adminService;

    public AdminController(IAdminService adminService)
    {
        _adminService = adminService;
    }

    private string RequireAdminId()
    {
        var adminId = User.Identity?.Name;
        if (string.IsNullOrWhiteSpace(adminId))
            throw new InvalidOperationException("Unauthorized");
        return adminId;
    }

    [HttpGet("dashboard")]
    public async Task<ActionResult<List<UserResponseDto>>> GetAllUsers()
    {
        var adminId = RequireAdminId();
        var users = await _adminService.GetAllUsersAsync(adminId);
        return Ok(users);
    }

    // React calls /admin/dashboard/search?keyword=...
    [HttpGet("dashboard/search")]
    public async Task<ActionResult<List<UserResponseDto>>> SearchUsersDashboard([FromQuery] string keyword)
    {
        var results = await _adminService.SearchUsersAsync(keyword ?? "");
        return Ok(results);
    }

    // Java currently exposes /admin/users/search; keep an alias for compatibility.
    [HttpGet("users/search")]
    public async Task<ActionResult<List<UserResponseDto>>> SearchUsers([FromQuery] string keyword)
    {
        var results = await _adminService.SearchUsersAsync(keyword ?? "");
        return Ok(results);
    }

    [HttpPost("users/add")]
    public async Task<ActionResult<UserResponseDto>> AddUser([FromBody] UserRequestDto dto)
    {
        var created = await _adminService.AddUserAsync(dto);
        return StatusCode(StatusCodes.Status201Created, created);
    }

    [HttpGet("users/{id}")]
    public async Task<ActionResult<UserResponseDto>> GetUserDetails([FromRoute] string id)
    {
        var user = await _adminService.GetUserDetailsAsync(id);
        return Ok(user);
    }

    [HttpPut("users/update/{id}")]
    public async Task<ActionResult<UserResponseDto>> UpdateUser([FromRoute] string id, [FromBody] BaseUserDto dto)
    {
        var updated = await _adminService.UpdateUserAsync(id, dto);
        return Ok(updated);
    }

    [HttpDelete("users/delete/{id}")]
    public async Task<IActionResult> DeleteUser([FromRoute] string id)
    {
        await _adminService.DeleteUserAsync(id);
        return NoContent();
    }

    [HttpPost("duties/add")]
    public async Task<ActionResult<Duty>> AddDuty([FromBody] Duty dutyData)
    {
        var adminId = RequireAdminId();
        var created = await _adminService.AddDutyAsync(dutyData, adminId);
        return StatusCode(StatusCodes.Status201Created, created);
    }

    [HttpGet("leaves/pending")]
    public async Task<ActionResult<List<Leave>>> GetPendingLeaves()
    {
        var pending = await _adminService.GetPendingLeavesAsync();
        return Ok(pending);
    }

    [HttpPut("leaves/{id:long}/approve")]
    public async Task<ActionResult<string>> ApproveLeave([FromRoute] long id)
    {
        var msg = await _adminService.ApproveLeaveAsync(id);
        return Ok(msg);
    }

    [HttpPut("leaves/{id:long}/reject")]
    public async Task<ActionResult<string>> RejectLeave([FromRoute] long id)
    {
        var msg = await _adminService.RejectLeaveAsync(id);
        return Ok(msg);
    }
}

