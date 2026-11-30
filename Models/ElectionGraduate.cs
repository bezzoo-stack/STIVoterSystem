using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace STI_VoterSystem.Models;

/// <summary>
/// Snapshot of a graduating student saved when an election is archived. The
/// snapshot keeps the archived list stable even if student records change later.
/// </summary>
public class ElectionGraduate
{
    [Key]
    public int ElectionGraduateId { get; set; }

    public int ElectionId { get; set; }

    [ForeignKey(nameof(ElectionId))]
    public virtual ElectionSetting? Election { get; set; }

    [MaxLength(50)]
    public string StudentId { get; set; } = string.Empty;

    [Required, MaxLength(200)]
    public string FullName { get; set; } = string.Empty;

    [MaxLength(150)]
    public string Email { get; set; } = string.Empty;

    [MaxLength(100)]
    public string Course { get; set; } = string.Empty;

    [MaxLength(100)]
    public string Program { get; set; } = string.Empty;

    [MaxLength(50)]
    public string YearLevel { get; set; } = string.Empty;

    public DateTime ArchivedAt { get; set; }
}
