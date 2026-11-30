namespace STI_VoterSystem.ViewModels;

public class CandidateVm
{
    public int CandidateId { get; set; }
    public int PositionId { get; set; }
    public string PositionName { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public string StudentId { get; set; } = string.Empty;
    public string PartyName { get; set; } = string.Empty;
    public string YearLevel { get; set; } = string.Empty;
    public string Course { get; set; } = string.Empty;
    public string? PhotoPath { get; set; }
    public string Platform { get; set; } = string.Empty;
    public bool IsActive { get; set; }
    public string CourseAndYear => string.IsNullOrWhiteSpace(YearLevel)
        ? Course
        : $"{Course} | {YearLevel}";
}

public class CandidateGroupVm
{
    public int PositionId { get; set; }
    public string PositionName { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public List<CandidateVm> Candidates { get; set; } = new();
}

public class PublicCandidatesViewModel
{
    public List<CandidateGroupVm> Groups { get; set; } = new();
    public bool IsElectionOpen { get; set; }
    public string ElectionName { get; set; } = string.Empty;
    public DateTime? StartDate { get; set; }
    public DateTime? EndDate { get; set; }
}