using APSRTC.Api.Data;
using APSRTC.Api.Data.Entities;
using APSRTC.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace APSRTC.Api.Services;

public sealed class LeaveService : ILeaveService
{
    private readonly AppDbContext _db;
    private readonly IEmailService _email;

    public LeaveService(AppDbContext db, IEmailService email)
    {
        _db = db;
        _email = email;
    }

    public async Task<(int StatusCode, LeaveResponseDto Body)> HandleLeaveRequestAsync(Leave dto)
    {
        var today = DateOnly.FromDateTime(DateTime.Now);

        var hasUserFoundInLeaveTable = await _db.Leaves.AnyAsync(l => l.UserId == dto.UserId);
        var leaveDetails = await _db.Leaves.FirstOrDefaultAsync(l => l.UserId == dto.UserId);

        // CASE - leave should be applied one day before!
        if (today.Equals(dto.FromDate))
        {
            return (400, new LeaveResponseDto
            {
                Redirect = "/leave-request",
                Message = "Leave should be applied one day before!"
            });
        }

        int daysBetween = dto.ToDate.DayNumber - dto.FromDate.DayNumber + 1;
        if (daysBetween != 2)
        {
            return (400, new LeaveResponseDto
            {
                Redirect = "/leave-request",
                Message = "Leave should be applied only for 2 days!"
            });
        }

        // CASE - Leave applied for the first time!
        if (!hasUserFoundInLeaveTable && leaveDetails == null)
        {
            dto.Status ??= "PENDING";
            _db.Leaves.Add(dto);
            await _db.SaveChangesAsync();

            await _email.SendLeaveMailAsync(dto.Email, dto.FromDate, dto.ToDate);
            return (200, new LeaveResponseDto
            {
                Redirect = "/dashboard",
                Message = "Successfully requested for leave!"
            });
        }

        // CASE - Leave already applied for these days!
        if (leaveDetails != null
            && leaveDetails.FromDate.Equals(dto.FromDate)
            && leaveDetails.ToDate.Equals(dto.ToDate))
        {
            return (400, new LeaveResponseDto
            {
                Redirect = "/dashboard",
                Message = "Leave already applied for these days!"
            });
        }

        if (leaveDetails != null && string.Equals(leaveDetails.Status, "PENDING", StringComparison.OrdinalIgnoreCase))
        {
            return (400, new LeaveResponseDto
            {
                Redirect = "redirect",
                Message = "Already an active leave is in pending!"
            });
        }

        // CASE - Leave details are updated successfully!
        if (leaveDetails != null)
        {
            leaveDetails.FromDate = dto.FromDate;
            leaveDetails.ToDate = dto.ToDate;
            leaveDetails.Reason = dto.Reason;
            leaveDetails.Status = "PENDING";

            await _db.SaveChangesAsync();
            await _email.SendLeaveMailAsync(dto.Email, dto.FromDate, dto.ToDate);

            return (200, new LeaveResponseDto
            {
                Redirect = "/dashboard",
                Message = "Leave details are updated successfully!"
            });
        }

        // Shouldn't happen if DB is consistent, but keep a deterministic behavior.
        return (400, new LeaveResponseDto
        {
            Redirect = "/dashboard",
            Message = "Unable to process leave request."
        });
    }

    public async Task<List<Leave>> GetPendingLeavesAsync()
    {
        return await _db.Leaves
            .Where(l => l.Status != null && l.Status == "PENDING")
            .ToListAsync();
    }

    public async Task<string> UpdateLeaveStatusAsync(long id, string status)
    {
        var leave = await _db.Leaves.FirstOrDefaultAsync(l => l.LeaveId == id);
        if (leave == null)
            throw new InvalidOperationException("Leave id not found!");

        if (string.Equals(status, "APPROVED", StringComparison.OrdinalIgnoreCase))
        {
            leave.Status = "APPROVED";
            await _db.SaveChangesAsync();
        }
        else
        {
            _db.Leaves.Remove(leave);
            await _db.SaveChangesAsync();
        }

        var subject = "Leave Request " + status;
        var message = string.Equals(status, "APPROVED", StringComparison.OrdinalIgnoreCase)
            ? "Your leave request has been " + status.ToLowerInvariant() + "."
            : "Sorry to inform that your leave request has been " + status.ToLowerInvariant() +
              " due to other circumstances. \n Thank you!";

        await _email.SendLeaveStatusMailAsync(leave.Email, message, subject);

        return string.Equals(status, "APPROVED", StringComparison.OrdinalIgnoreCase)
            ? "Leave approved!"
            : "Leave rejected!";
    }
}

