using System.ComponentModel.DataAnnotations;

namespace APSRTC.Api.Data.Entities;

public class PreviousDuty
{
    [Key]
    public string UserId { get; set; } = default!;

    [Required]
    public string District { get; set; } = default!;

    [Required]
    public string Depo { get; set; } = default!;

    [Required]
    public string Village { get; set; } = default!;

    [Required]
    public string BusType { get; set; } = default!;

    [Required]
    public string StartDate { get; set; } = default!;

    [Required]
    public string EndDate { get; set; } = default!;

    [Required]
    public string StartTime { get; set; } = default!;

    [Required]
    public string EndTime { get; set; } = default!;
}

