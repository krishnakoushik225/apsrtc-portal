using System.ComponentModel.DataAnnotations;

namespace APSRTC.Api.Data.Entities;

public class Duty
{
    [Key]
    public long Id { get; set; }

    [Required]
    public string District { get; set; } = default!;

    [Required]
    public string Depo { get; set; } = default!;

    [Required]
    public string Village { get; set; } = default!;

    [Required]
    public string BusType { get; set; } = default!;

    // Persisted as DATE string in your JS/Java app
    [Required]
    public string StartDate { get; set; } = default!;

    [Required]
    public string EndDate { get; set; } = default!;

    [Required]
    public string StartTime { get; set; } = default!;

    [Required]
    public string EndTime { get; set; } = default!;
}

