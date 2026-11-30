using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace STI_VoterSystem.Models;

public class Position
{
    [Key]
    public int PositionId { get; set; }

    [Required, MaxLength(100)]
    public string PositionName { get; set; } = string.Empty;

    [MaxLength(255)]
    public string Description { get; set; } = string.Empty;

    public int MaxVotes { get; set; } = 1;

    public bool IsActive { get; set; } = true;

    [InverseProperty(nameof(Candidate.Position))]
    public virtual ICollection<Candidate> Candidates { get; set; } = new List<Candidate>();

    [InverseProperty(nameof(Vote.Position))]
    public virtual ICollection<Vote> Votes { get; set; } = new List<Vote>();
}