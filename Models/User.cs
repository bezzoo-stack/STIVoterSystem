using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace STI_VoterSystem.Models;

public class User
{
    [Key]
    public int UserId { get; set; }

    [Required, MaxLength(50)]
    public string StudentId { get; set; } = string.Empty;

    [Required, MaxLength(150)]
    public string FullName { get; set; } = string.Empty;

    [Required, MaxLength(150)]
    public string Email { get; set; } = string.Empty;

    [Required, MaxLength(255)]
    public string PasswordHash { get; set; } = string.Empty;

    [MaxLength(255)]
    public string? OneTimePasswordHash { get; set; }

    public DateTime? OneTimePasswordExpiresAt { get; set; }

    [Required, MaxLength(20)]
    public string Role { get; set; } = "Student";

    [MaxLength(100)]
    public string Course { get; set; } = string.Empty;

    [MaxLength(50)]
    public string YearLevel { get; set; } = string.Empty;

    public bool HasVoted { get; set; }

    public bool IsActive { get; set; } = true;

    public DateTime CreatedAt { get; set; } = DateTime.Now;

    [InverseProperty(nameof(Vote.User))]
    public virtual ICollection<Vote> Votes { get; set; } = new List<Vote>();
}