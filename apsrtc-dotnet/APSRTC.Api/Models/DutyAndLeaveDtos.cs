namespace APSRTC.Api.Models;

public sealed class DutyResponseDto
{
    public string District { get; set; } = default!;
    public string Depo { get; set; } = default!;
    public string Village { get; set; } = default!;
    public string BusType { get; set; } = default!;
    public string StartDate { get; set; } = default!;
    public string EndDate { get; set; } = default!;
    public string StartTime { get; set; } = default!;
    public string EndTime { get; set; } = default!;
}

public sealed class LeaveResponseDto
{
    public string Redirect { get; set; } = default!;
    public string Message { get; set; } = default!;
}