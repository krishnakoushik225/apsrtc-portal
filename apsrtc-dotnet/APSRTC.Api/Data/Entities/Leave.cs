using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace APSRTC.Api.Data.Entities;

public class Leave
{
    [Key]
    public long LeaveId { get; set; }

    [Required]
    public string Name { get; set; } = default!;

    [Required]
    public string UserId { get; set; } = default!;

    [Required]
    public string Email { get; set; } = default!;

    [Required]
    public string Reason { get; set; } = default!;

    // Stored as DATE-only (yyyy-MM-dd) in JSON
    public DateOnly FromDate { get; set; }
    public DateOnly ToDate { get; set; }

    public string? Status { get; set; }
}

