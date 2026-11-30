namespace STI_VoterSystem.ViewModels;

public class StudentDashboardViewModel
{
    public string FullName { get; set; } = string.Empty;
    public string StudentId { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string Course { get; set; } = string.Empty;
    public string YearLevel { get; set; } = string.Empty;
    public bool HasVoted { get; set; }
    public DateTime? VotedAt { get; set; }

    public string ElectionName { get; set; } = string.Empty;
    public string ElectionStatus { get; set; } = string.Empty;
    public DateTime? VotingDeadline { get; set; }
    public bool IsElectionOpen { get; set; }
}

public class StudentStatusViewModel
{
    public string FullName { get; set; } = string.Empty;
    public string StudentId { get; set; } = string.Empty;
    public bool HasVoted { get; set; }
    public DateTime? VotedAt { get; set; }
}