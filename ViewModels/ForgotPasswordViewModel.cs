using System.ComponentModel.DataAnnotations;

namespace STI_VoterSystem.ViewModels;

public class ForgotPasswordViewModel
{
    [Required(ErrorMessage = "Student ID is required.")]
    [StringLength(50)]
    [Display(Name = "Student ID")]
    public string StudentId { get; set; } = string.Empty;

    [Required(ErrorMessage = "Email is required.")]
    [EmailAddress(ErrorMessage = "Enter a valid email address.")]
    [Display(Name = "Email")]
    public string Email { get; set; } = string.Empty;
}
