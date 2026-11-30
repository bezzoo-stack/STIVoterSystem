using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace STI_VoterSystem.Models;

public class RegisteredStudent
{
    [Key]
    public int Id { get; set; }

    [Required, MaxLength(200)]
    public string FullName { get; set; } = string.Empty;

    [Required, MaxLength(50)]
    public string Program { get; set; } = string.Empty;

    [Required, MaxLength(20)]
    public string YearLevel { get; set; } = string.Empty;

    [Required, MaxLength(200)]
    public string NormalizedName { get; set; } = string.Empty;

    [InverseProperty(nameof(Candidate.RegisteredStudent))]
    public virtual ICollection<Candidate> Candidates { get; set; } = new List<Candidate>();
}
