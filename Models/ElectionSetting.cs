using System.ComponentModel.DataAnnotations;

namespace STI_VoterSystem.Models;

public class ElectionSetting
{
    [Key]
    public int ElectionId { get; set; }

    [Required, MaxLength(150)]
    public string ElectionName { get; set; } = string.Empty;

    [MaxLength(500)]
    public string Description { get; set; } = string.Empty;

    public DateTime StartDate { get; set; }

    public DateTime EndDate { get; set; }

    public bool IsActive { get; set; }

    public bool IsArchived { get; set; }

    /// <summary>
    /// When true, result counts are shown publicly even while voting is open.
    /// When false (default), public results stay hidden until the voting window
    /// closes so interim counts cannot influence voters.
    /// </summary>
    public bool ResultsPublished { get; set; }

    public DateTime? ArchivedAt { get; set; }

    public virtual ICollection<ElectionGraduate> Graduates { get; set; } = new List<ElectionGraduate>();

    /// <summary>
    /// An election is open for voting only when it is active AND the current time
    /// falls inside the configured voting window (StartDate .. EndDate).
    /// </summary>
    public bool IsOpen(DateTime now)
        => !IsArchived && IsActive && now >= StartDate && now <= EndDate;
}