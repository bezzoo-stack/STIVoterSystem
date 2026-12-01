using System.ComponentModel.DataAnnotations;

namespace STI_VoterSystem.ViewModels;

public class AdminDashboardViewModel
{
    public int TotalStudents { get; set; }
    public int TotalVoted { get; set; }
    public int TotalNotVoted { get; set; }
    public decimal TurnoutPercent { get; set; }
    public int TotalCandidates { get; set; }
    public int TotalPositions { get; set; }
    public int TotalRegisteredStudents { get; set; }
    public List<AdminRegisteredProgramViewModel> RegisteredPrograms { get; set; } = new();
    public string ElectionName { get; set; } = string.Empty;
    public string ElectionStatus { get; set; } = string.Empty;
    public DateTime? StartDate { get; set; }
    public DateTime? EndDate { get; set; }
}

public class AdminRegisteredProgramViewModel
{
    public string Program { get; set; } = string.Empty;
    public int Count { get; set; }
}

public class AdminImportStudentsViewModel
{
    public string FilePath { get; set; } = string.Empty;
    public int RegisteredCount { get; set; }
    public int? Imported { get; set; }
    public int? SkippedBlankRows { get; set; }
    public int? SkippedDuplicates { get; set; }
    public bool HasResult => Imported.HasValue;
    public List<AdminRegisteredStudentRowViewModel> Students { get; set; } = new();
}

public class AdminRegisteredStudentRowViewModel
{
    public int Id { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string Program { get; set; } = string.Empty;
    public string YearLevel { get; set; } = string.Empty;
}

public class AdminStudentRowViewModel
{
    public int UserId { get; set; }
    public string StudentId { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string Course { get; set; } = string.Empty;
    public string YearLevel { get; set; } = string.Empty;
    public bool IsActive { get; set; }
    public bool HasVoted { get; set; }
    public DateTime? VotedAt { get; set; }
    public bool HasActiveOtp { get; set; }
    public DateTime? OtpExpiresAt { get; set; }
    public DateTime CreatedAt { get; set; }
}

public class AdminStudentsViewModel
{
    public List<AdminStudentRowViewModel> Students { get; set; } = new();
    public string Search { get; set; } = string.Empty;
    public string Filter { get; set; } = "All";
}

public class AdminStudentFormViewModel
{
    public int UserId { get; set; }
    public string StudentId { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string Course { get; set; } = string.Empty;
    public string YearLevel { get; set; } = string.Empty;
    public bool IsActive { get; set; } = true;
    public string Password { get; set; } = string.Empty;
    public bool ResetPassword { get; set; }
}

public class AdminResetPasswordViewModel
{
    public int UserId { get; set; }

    public string StudentId { get; set; } = string.Empty;

    public string FullName { get; set; } = string.Empty;

    [Required(ErrorMessage = "New password is required.")]
    [StringLength(100, MinimumLength = 8, ErrorMessage = "Password must be at least 8 characters long.")]
    [DataType(DataType.Password)]
    [Display(Name = "New Password")]
    public string NewPassword { get; set; } = string.Empty;

    [Required(ErrorMessage = "Please confirm the new password.")]
    [DataType(DataType.Password)]
    [Compare(nameof(NewPassword), ErrorMessage = "Password and confirmation do not match.")]
    [Display(Name = "Confirm New Password")]
    public string ConfirmPassword { get; set; } = string.Empty;
}

public class AdminElectionGraduatesViewModel
{
    public int ElectionId { get; set; }
    public string ElectionName { get; set; } = string.Empty;
    public DateTime? ArchivedAt { get; set; }
    public List<AdminElectionGraduateRowViewModel> Graduates { get; set; } = new();
}

public class AdminElectionGraduateRowViewModel
{
    public string StudentId { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string Course { get; set; } = string.Empty;
    public string Program { get; set; } = string.Empty;
    public string YearLevel { get; set; } = string.Empty;
}

public class VotingMonitorViewModel
{
    public int TotalStudents { get; set; }
    public int TotalVoted { get; set; }
    public int TotalNotVoted { get; set; }
    public decimal TurnoutPercent { get; set; }
    public List<AdminStudentRowViewModel> Students { get; set; } = new();
    public string Search { get; set; } = string.Empty;
    public string Filter { get; set; } = "All";
}

public class AdminAuditLogRowViewModel
{
    public int AuditLogId { get; set; }
    public string Action { get; set; } = string.Empty;
    public string? EntityType { get; set; }
    public string? EntityId { get; set; }
    public string? Details { get; set; }
    public string? ActorName { get; set; }
    public string? IpAddress { get; set; }
    public DateTime CreatedAt { get; set; }
}

public class AdminAuditLogsViewModel
{
    public List<AdminAuditLogRowViewModel> Entries { get; set; } = new();
    public string Search { get; set; } = string.Empty;
    public string Action { get; set; } = "All";
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 50;
    public int TotalCount { get; set; }
    public int TotalPages => PageSize <= 0 ? 1 : Math.Max(1, (int)Math.Ceiling((double)TotalCount / PageSize));
    public List<string> Actions { get; set; } = new();
}