using System;
using APSRTC.Api.Data;
using APSRTC.Api.Data.Entities;
using APSRTC.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace APSRTC.Api.Services;

public sealed class DutyService : IDutyService
{
    private readonly AppDbContext _db;

    public DutyService(AppDbContext db)
    {
        _db = db;
    }

    public async Task<DutyResponse> AssignDutyAsync(UserResponseDto user)
    {
        var today = DateOnly.FromDateTime(DateTime.Now);
        if (user.CreatedDate.Equals(today))
        {
            var na = NotAvailableDutyDto();
            return new DutyResponse("User is created today!", na, na);
        }

        var availableDuties = await _db.DutyDetails
            .Where(d => d.District == user.District && d.Depo == user.Depo)
            .ToListAsync();

        if (availableDuties.Count == 0)
            throw new InvalidOperationException("No duties available for this user.");

        long currentTimeMillis = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();

        var loginHistory = await _db.LoginHistories
            .Include(l => l.Data)
            .FirstOrDefaultAsync(l => l.UserId == user.Id);

        var prevDuty = await _db.PreviousDuties
            .FirstOrDefaultAsync(p => p.UserId == user.Id);

        var userLeaveDetails = await _db.Leaves
            .FirstOrDefaultAsync(l => l.UserId == user.Id);

        bool hasTimeStampFound = loginHistory != null;
        bool hasPrevDutyFound = prevDuty != null;

        // CASE: Applied for leave, not done any duty yet
        if (!hasTimeStampFound && !hasPrevDutyFound)
        {
            if (userLeaveDetails != null
                && (userLeaveDetails.FromDate.Equals(today) || userLeaveDetails.ToDate.Equals(today))
                && string.Equals(userLeaveDetails.Status, "APPROVED", StringComparison.OrdinalIgnoreCase))
            {
                var notAvailableDuty = CreateNotAvailableDutyEntity();
                loginHistory = new LoginHistory
                {
                    UserId = user.Id,
                    Timestamp = currentTimeMillis,
                    Data = notAvailableDuty
                };
                _db.LoginHistories.Add(loginHistory);
                await _db.SaveChangesAsync();

                var naDto = NotAvailableDutyDto();
                return new DutyResponse("User is on leave!", naDto, naDto);
            }

            // CASE: no timestamps in the database, no leaves in the database
            var randomDuty = GetRandomDuty(availableDuties);
            var dutyCopy = CopyDutyForLogin(randomDuty);

            loginHistory = new LoginHistory
            {
                UserId = user.Id,
                Timestamp = currentTimeMillis,
                Data = dutyCopy
            };
            _db.LoginHistories.Add(loginHistory);

            // Remove by village (matches Java logic)
            var toDelete = await _db.DutyDetails
                .Where(d => d.Village == randomDuty.Village)
                .ToListAsync();
            if (toDelete.Count > 0)
                _db.DutyDetails.RemoveRange(toDelete);

            await _db.SaveChangesAsync();

            var assigned = ToDutyDto(randomDuty);
            var notAvailable = NotAvailableDutyDto();
            return new DutyResponse("Duty assigned for user!", assigned, notAvailable);
        }

        // CASE: within the 2-day window -> display current duty in progress
        if (hasTimeStampFound && (currentTimeMillis - loginHistory!.Timestamp) <= 2L * 24 * 60 * 60 * 1000)
        {
            var prev = prevDuty == null ? NotAvailableDutyDto() : ToDutyDtoFromPrev(prevDuty);
            var assigned = ToDutyDto(loginHistory!.Data);
            return new DutyResponse("Current duty is in progress!", assigned, prevDuty == null ? NotAvailableDutyDto() : ToDutyDtoFromPrev(prevDuty));
        }

        // CASE: more than 2 days have passed
        if (userLeaveDetails != null
            && (userLeaveDetails.FromDate.Equals(today) || userLeaveDetails.ToDate.Equals(today))
            && string.Equals(userLeaveDetails.Status, "APPROVED", StringComparison.OrdinalIgnoreCase))
        {
            var oldDutyLoginHistory = await _db.LoginHistories
                .Include(l => l.Data)
                .FirstOrDefaultAsync(l => l.UserId == user.Id);

            if (oldDutyLoginHistory == null)
                throw new InvalidOperationException("Login history not found for user.");

            var oldDutySnapshot = oldDutyLoginHistory.Data;

            var notAvailableDuty = CreateNotAvailableDutyEntity();
            oldDutyLoginHistory.Timestamp = currentTimeMillis;
            oldDutyLoginHistory.Data = notAvailableDuty;
            _db.LoginHistories.Update(oldDutyLoginHistory);

            // Update prev-duty with the old duty snapshot (as in Java mapper behavior).
            var prevDutyDto = UpdatePrevDutyDetails(user.Id, oldDutySnapshot);

            await _db.SaveChangesAsync();

            return new DutyResponse("More than 2 days, reset the login timestamp!", NotAvailableDutyDto(), prevDutyDto);
        }

        // Regular employee path
        var random = GetRandomDuty(availableDuties);

        // remove duties by village (matches Java)
        var toDeleteRandom = await _db.DutyDetails
            .Where(d => d.Village == random.Village)
            .ToListAsync();
        if (toDeleteRandom.Count > 0)
            _db.DutyDetails.RemoveRange(toDeleteRandom);

        var oldDutyLogin = await _db.LoginHistories
            .Include(l => l.Data)
            .FirstOrDefaultAsync(l => l.UserId == user.Id);

        if (oldDutyLogin == null)
            throw new InvalidOperationException("Login history not found for user.");

        var oldDuty = oldDutyLogin.Data;

        var existingPrev = await _db.PreviousDuties.FirstOrDefaultAsync(p => p.UserId == user.Id);

        // Always update the previous-duty record with the old duty data.
        var prevToReturn = UpdatePrevDutyDetails(user.Id, oldDuty, existingPrev);

        oldDutyLogin.Timestamp = currentTimeMillis;
        oldDutyLogin.Data = CopyDutyForLogin(random);
        _db.LoginHistories.Update(oldDutyLogin);

        await _db.SaveChangesAsync();

        return new DutyResponse("Regular employee not on leave!", ToDutyDto(random),
            prevToReturn == null ? NotAvailableDutyDto() : ToDutyDtoFromPrev(prevToReturn));
    }

    private static Duty GetRandomDuty(List<Duty> availableDuties)
    {
        if (availableDuties == null || availableDuties.Count == 0)
            throw new ArgumentException("List of duties cannot be empty!");
        return availableDuties[Random.Shared.Next(availableDuties.Count)];
    }

    private static DutyResponseDto NotAvailableDutyDto()
    {
        return new DutyResponseDto
        {
            District = "Not Available",
            Depo = "Not Available",
            Village = "Not Available",
            BusType = "Not Available",
            StartDate = "Not Available",
            EndDate = "Not Available",
            StartTime = "Not Available",
            EndTime = "Not Available"
        };
    }

    private static Duty CopyDutyForLogin(Duty source)
    {
        return new Duty
        {
            District = source.District,
            Depo = source.Depo,
            Village = source.Village,
            BusType = source.BusType,
            StartDate = source.StartDate,
            EndDate = source.EndDate,
            StartTime = source.StartTime,
            EndTime = source.EndTime
        };
    }

    private static DutyResponseDto ToDutyDto(Duty duty)
    {
        return new DutyResponseDto
        {
            District = duty.District,
            Depo = duty.Depo,
            Village = duty.Village,
            BusType = duty.BusType,
            StartDate = duty.StartDate,
            EndDate = duty.EndDate,
            StartTime = duty.StartTime,
            EndTime = duty.EndTime
        };
    }

    private static DutyResponseDto ToDutyDtoFromPrev(PreviousDuty duty)
    {
        return new DutyResponseDto
        {
            District = duty.District,
            Depo = duty.Depo,
            Village = duty.Village,
            BusType = duty.BusType,
            StartDate = duty.StartDate,
            EndDate = duty.EndDate,
            StartTime = duty.StartTime,
            EndTime = duty.EndTime
        };
    }

    private DutyResponseDto UpdatePrevDutyDetails(string userId, Duty oldDuty)
    {
        var prev = _db.PreviousDuties.FirstOrDefault(p => p.UserId == userId);
        if (prev == null)
        {
            prev = new PreviousDuty
            {
                UserId = userId,
                District = oldDuty.District,
                Depo = oldDuty.Depo,
                Village = oldDuty.Village,
                BusType = oldDuty.BusType,
                StartDate = oldDuty.StartDate,
                EndDate = oldDuty.EndDate,
                StartTime = oldDuty.StartTime,
                EndTime = oldDuty.EndTime
            };
            _db.PreviousDuties.Add(prev);
        }
        else
        {
            prev.UserId = userId;
            prev.District = oldDuty.District;
            prev.Depo = oldDuty.Depo;
            prev.Village = oldDuty.Village;
            prev.BusType = oldDuty.BusType;
            prev.StartDate = oldDuty.StartDate;
            prev.EndDate = oldDuty.EndDate;
            prev.StartTime = oldDuty.StartTime;
            prev.EndTime = oldDuty.EndTime;
            _db.PreviousDuties.Update(prev);
        }

        return ToDutyDtoFromPrev(prev);
    }

    private PreviousDuty UpdatePrevDutyDetails(string userId, Duty oldDuty, PreviousDuty? existing)
    {
        var prev = existing ?? new PreviousDuty { UserId = userId };
        prev.District = oldDuty.District;
        prev.Depo = oldDuty.Depo;
        prev.Village = oldDuty.Village;
        prev.BusType = oldDuty.BusType;
        prev.StartDate = oldDuty.StartDate;
        prev.EndDate = oldDuty.EndDate;
        prev.StartTime = oldDuty.StartTime;
        prev.EndTime = oldDuty.EndTime;

        if (existing == null)
            _db.PreviousDuties.Add(prev);
        else
            _db.PreviousDuties.Update(prev);

        return prev;
    }

    private static Duty CreateNotAvailableDutyEntity()
    {
        return new Duty
        {
            District = "Not Available",
            Depo = "Not Available",
            Village = "Not Available",
            BusType = "Not Available",
            StartDate = "Not Available",
            EndDate = "Not Available",
            StartTime = "Not Available",
            EndTime = "Not Available"
        };
    }
}

