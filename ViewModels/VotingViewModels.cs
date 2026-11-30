using System.ComponentModel.DataAnnotations;

namespace STI_VoterSystem.ViewModels;

/// <summary>One selection (or empty selection) for a single position on the ballot.</summary>
public class BallotSelectionViewModel
{
    public int PositionId { get; set; }

    public int? CandidateId { get; set; }
}

/// <summary>Submitted ballot - one entry per position.</summary>
public class BallotSubmissionViewModel
{
    public List<BallotSelectionViewModel> Selections { get; set; } = new();
}

/// <summary>Candidate card rendered on the ballot.</summary>
public class BallotCandidateViewModel
{
    public int CandidateId { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string Course { get; set; } = string.Empty;
    public string YearLevel { get; set; } = string.Empty;
    public string PartyName { get; set; } = string.Empty;
    public string? PhotoPath { get; set; }
    public string Platform { get; set; } = string.Empty;
}

/// <summary>One position (ballot section) with its candidate cards.</summary>
public class BallotPositionViewModel
{
    public int PositionId { get; set; }
    public string PositionName { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public List<BallotCandidateViewModel> Candidates { get; set; } = new();
}

/// <summary>The whole ballot for the voting page.</summary>
public class BallotViewModel
{
    public string ElectionName { get; set; } = string.Empty;
    public string ElectionStatus { get; set; } = string.Empty;
    public List<BallotPositionViewModel> Positions { get; set; } = new();
}

/// <summary>Line item on the review page.</summary>
public class ReviewItemViewModel
{
    public int PositionId { get; set; }
    public string PositionName { get; set; } = string.Empty;
    public int CandidateId { get; set; }
    public string CandidateName { get; set; } = string.Empty;
}

public class ReviewViewModel
{
    public string ElectionName { get; set; } = string.Empty;
    public List<ReviewItemViewModel> Items { get; set; } = new();
}

public class VoteSuccessViewModel
{
    public DateTime VotedAt { get; set; }
    public string ReferenceNumber { get; set; } = string.Empty;
    public string ElectionName { get; set; } = string.Empty;
}