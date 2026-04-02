using System.ComponentModel.DataAnnotations;

namespace APSRTC.Api.Data.Entities;

public class User
{
    [Key]
    public string Id { get; set; } = default!;

    [Required]
    public string Name { get; set; } = default!;

    [Required]
    [EmailAddress]
    public string Email { get; set; } = default!;

    [Required]
    public string ContactNumber { get; set; } = default!;

    [Required]
    public string Category { get; set; } = default!;

    [Required]
    public string District { get; set; } = default!;

    [Required]
    public string Depo { get; set; } = default!;

    [Required]
    public string Password { get; set; } = default!;

    public DateOnly CreatedDate { get; set; }
}

