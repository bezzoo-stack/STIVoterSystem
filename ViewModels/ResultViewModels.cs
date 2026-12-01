namespace STI_VoterSystem.ViewModels;

public class ResultCandidateViewModel
{
    public int CandidateId { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string PartyName { get; set; } = string.Empty;
    public string Course { get; set; } = string.Empty;
    public string YearLevel { get; set; } = string.Empty;
    public string? PhotoPath { get; set; }
    public int Votes { get; set; }
    public double Percent { get; set; }
    public int Rank { get; set; }
    public int MaxVotes { get; set; }
}

public class ResultPositionViewModel
{
    public int PositionId { get; set; }
    public string PositionName { get; set; } = string.Empty;
    public int MaxVotes { get; set; }
    public List<ResultCandidateViewModel> Candidates { get; set; } = new();
    public int TotalVotes { get; set; }
}

public class ResultsViewModel
{
    public int? ElectionId { get; set; }
    public string ElectionName { get; set; } = string.Empty;
    public string ElectionStatus { get; set; } = string.Empty;
    public bool IsElectionArchived { get; set; }
    public int TotalVotes { get; set; }
    public int TotalBallots { get; set; }
    public int TotalStudents { get; set; }
    public double OverallPercent { get; set; }
    public bool ResultsPublished { get; set; }
    public bool IsElectionOpen { get; set; }
    public bool ResultsHidden { get; set; }
    public List<ResultPositionViewModel> Positions { get; set; } = new();
}