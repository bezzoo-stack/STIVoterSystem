using System.ComponentModel.DataAnnotations;

namespace STI_VoterSystem.Models;

public class SystemSetting
{
    [Key]
    public int SystemSettingId { get; set; }

    [Required, MaxLength(200)]
    public string SiteUrl { get; set; } = "http://localhost:5000";

    public DateTime UpdatedAt { get; set; } = DateTime.Now;
}
