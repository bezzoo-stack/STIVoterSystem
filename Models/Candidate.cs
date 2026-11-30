using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace STI_VoterSystem.Models;

public class Candidate
{
    [Key]
    public int CandidateId { get; set; }

    public int PositionId { get; set; }

    [Required, MaxLength(150)]
    public string FullName { get; set; } = string.Empty;

    [Required, MaxLength(50)]
    public string StudentId { get; set; } = string.Empty;

    public int? RegisteredStudentId { get; set; }

    [MaxLength(100)]
    public string PartyName { get; set; } = string.Empty;

    [MaxLength(50)]
    public string YearLevel { get; set; } = string.Empty;

    [MaxLength(100)]
    public string Course { get; set; } = string.Empty;

    [MaxLength(255)]
    public string? PhotoPath { get; set; }

    [MaxLength(1000)]
    public string Platform { get; set; } = string.Empty;

    public bool IsActive { get; set; } = true;

    [ForeignKey(nameof(PositionId))]
    public virtual Position Position { get; set; } = null!;

    [ForeignKey(nameof(RegisteredStudentId))]
    public virtual RegisteredStudent? RegisteredStudent { get; set; }

    [InverseProperty(nameof(Vote.Candidate))]
    public virtual ICollection<Vote> Votes { get; set; } = new List<Vote>();
}