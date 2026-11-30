using System.ComponentModel.DataAnnotations;

namespace STI_VoterSystem.ViewModels;

public class CandidateFormViewModel
{
    public int CandidateId { get; set; }

    [Required(ErrorMessage = "Full name is required.")]
    [StringLength(150)]
    [Display(Name = "Full Name")]
    public string FullName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Student ID is required.")]
    [StringLength(50)]
    [Display(Name = "Student ID")]
    public string StudentId { get; set; } = string.Empty;

    [Display(Name = "Official Student List")]
    public int? RegisteredStudentId { get; set; }

    [Required(ErrorMessage = "Please select a position.")]
    [Display(Name = "Position")]
    public int PositionId { get; set; }

    [StringLength(100)]
    [Display(Name = "Party")]
    public string PartyName { get; set; } = string.Empty;

    [StringLength(100)]
    [Display(Name = "Course")]
    public string Course { get; set; } = string.Empty;

    [StringLength(50)]
    [Display(Name = "Year Level")]
    public string YearLevel { get; set; } = string.Empty;

    [Display(Name = "Photo")]
    public IFormFile? Photo { get; set; }

    public string? ExistingPhotoPath { get; set; }

    [StringLength(1000)]
    [Display(Name = "Platform")]
    public string Platform { get; set; } = string.Empty;

    [Display(Name = "Active")]
    public bool IsActive { get; set; } = true;

    public List<PositionOptionVm> Positions { get; set; } = new();

    public List<RegisteredStudentOptionVm> RegisteredStudents { get; set; } = new();
}

public class PositionOptionVm
{
    public int PositionId { get; set; }
    public string PositionName { get; set; } = string.Empty;
}

public class RegisteredStudentOptionVm
{
    public int Id { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string Program { get; set; } = string.Empty;
    public string YearLevel { get; set; } = string.Empty;
    public string NormalizedName { get; set; } = string.Empty;

    public string DisplayText => string.IsNullOrWhiteSpace(Program)
        ? FullName
        : $"{FullName} ({Program} - {YearLevel})";
}

public class AdminPositionRowViewModel
{
    public int PositionId { get; set; }
    public string PositionName { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public bool IsActive { get; set; }
    public int CandidateCount { get; set; }
    public int VoteCount { get; set; }
}

public class AdminPositionsViewModel
{
    public List<AdminPositionRowViewModel> Positions { get; set; } = new();
}

public class PositionFormViewModel
{
    public int PositionId { get; set; }

    [Required(ErrorMessage = "Position name is required.")]
    [StringLength(100)]
    [Display(Name = "Position")]
    public string PositionName { get; set; } = string.Empty;

    [StringLength(255)]
    [Display(Name = "Description")]
    public string Description { get; set; } = string.Empty;

    [Display(Name = "Max votes per student")]
    public int MaxVotes { get; set; } = 1;

    [Display(Name = "Active")]
    public bool IsActive { get; set; } = true;
}

public class ElectionFormViewModel
{
    public int ElectionId { get; set; }

    [Required(ErrorMessage = "Election name is required.")]
    [StringLength(150)]
    [Display(Name = "Election Name")]
    public string ElectionName { get; set; } = string.Empty;

    [StringLength(500)]
    [Display(Name = "Description")]
    public string Description { get; set; } = string.Empty;

    [Required(ErrorMessage = "Start date is required.")]
    [Display(Name = "Start Date")]
    public DateTime StartDate { get; set; }

    [Required(ErrorMessage = "End date is required.")]
    [Display(Name = "End Date")]
    public DateTime EndDate { get; set; }

    [Display(Name = "Active")]
    public bool IsActive { get; set; }

    public bool IsArchived { get; set; }

    public DateTime? ArchivedAt { get; set; }

    public int GraduateCount { get; set; }
}

public class AdminElectionViewModel
{
    public List<ElectionFormViewModel> Elections { get; set; } = new();
}