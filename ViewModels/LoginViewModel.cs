using System.ComponentModel.DataAnnotations;

namespace STI_VoterSystem.ViewModels;

public class LoginViewModel
{
    [Required(ErrorMessage = "Student ID or email is required.")]
    [StringLength(150)]
    [Display(Name = "Student ID / Email")]
    public string StudentId { get; set; } = string.Empty;

    [Required(ErrorMessage = "Password is required.")]
    [DataType(DataType.Password)]
    [Display(Name = "Password")]
    public string Password { get; set; } = string.Empty;

    [StringLength(6, MinimumLength = 6, ErrorMessage = "Enter the 6-digit one-time password.")]
    [RegularExpression(@"^\d{6}$", ErrorMessage = "The one-time password must be 6 digits.")]
    [Display(Name = "One-time password")]
    public string? OneTimePassword { get; set; }

    [Display(Name = "Remember me")]
    public bool RememberMe { get; set; }
}