using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace STI_VoterSystem.Models;

public class Vote
{
    [Key]
    public int VoteId { get; set; }

    public int UserId { get; set; }

    public int CandidateId { get; set; }

    public int PositionId { get; set; }

    public DateTime VotedAt { get; set; } = DateTime.Now;

    [ForeignKey(nameof(UserId))]
    public virtual User User { get; set; } = null!;

    [ForeignKey(nameof(CandidateId))]
    public virtual Candidate Candidate { get; set; } = null!;

    [ForeignKey(nameof(PositionId))]
    public virtual Position Position { get; set; } = null!;
}