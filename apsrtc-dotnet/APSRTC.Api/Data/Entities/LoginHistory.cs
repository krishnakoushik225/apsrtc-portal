using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace APSRTC.Api.Data.Entities;

public class LoginHistory
{
    [Key]
    public string UserId { get; set; } = default!;

    public long Timestamp { get; set; }

    // Matches Hibernate default join column name: data_id
    public long DataId { get; set; }

    public Duty Data { get; set; } = default!;
}

