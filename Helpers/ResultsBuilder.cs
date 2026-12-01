using Microsoft.EntityFrameworkCore;
using STI_VoterSystem.Data;
using STI_VoterSystem.Models;
using STI_VoterSystem.ViewModels;

namespace STI_VoterSystem.Helpers;

/// <summary>
/// Builds the vote-tally view model used by both the public and administrative
/// results pages so tallies, ranking and turnout are calculated in one place.
/// </summary>
public static class ResultsBuilder
{
    public static async Task<ResultsViewModel> BuildAsync(
        ApplicationDbContext context,
        ElectionSetting? election,
        bool onlyActiveCandidates)
    {
        ArgumentNullException.ThrowIfNull(context);

        var now = DateTime.Now;

        var positions = await context.Positions
            .Where(p => p.IsActive)
            .OrderBy(p => p.PositionId)
            .ToListAsync();

        var positionIds = positions.Select(p => p.PositionId).ToList();

        var votes = await context.Votes
            .Where(v => positionIds.Contains(v.PositionId))
            .GroupBy(v => new { v.PositionId, v.CandidateId })
            .Select(g => new { g.Key.PositionId, g.Key.CandidateId, Count = g.Count() })
            .ToListAsync();

        var candidateQuery = context.Candidates.Where(c => positionIds.Contains(c.PositionId));
        if (onlyActiveCandidates)
            candidateQuery = candidateQuery.Where(c => c.IsActive);

        var candidates = await candidateQuery.ToListAsync();

        var totalStudents = await context.Users.CountAsync(u => u.Role == "Student");
        var totalBallots = await context.Users.CountAsync(u => u.Role == "Student" && u.HasVoted);

        var model = new ResultsViewModel
        {
            ElectionId = election?.ElectionId,
            ElectionName = election?.ElectionName ?? "Election Results",
            ElectionStatus = Display.ElectionStatus(election, now),
            IsElectionArchived = election?.IsArchived ?? false,
            TotalStudents = totalStudents,
            TotalBallots = totalBallots,
            TotalVotes = votes.Sum(v => v.Count),
            ResultsPublished = election?.ResultsPublished ?? false,
            IsElectionOpen = election != null && election.IsOpen(now),
            Positions = new List<ResultPositionViewModel>(),
            OverallPercent = totalStudents == 0 ? 0 : totalBallots * 100.0 / totalStudents
        };

        foreach (var position in positions)
        {
            var positionVotes = votes.Where(v => v.PositionId == position.PositionId).ToList();
            var totalForPosition = positionVotes.Sum(v => v.Count);

            var positionViewModel = new ResultPositionViewModel
            {
                PositionId = position.PositionId,
                PositionName = position.PositionName,
                TotalVotes = totalForPosition,
                MaxVotes = position.MaxVotes,
                Candidates = new List<ResultCandidateViewModel>()
            };

            foreach (var candidate in candidates.Where(c => c.PositionId == position.PositionId))
            {
                var count = positionVotes.FirstOrDefault(v => v.CandidateId == candidate.CandidateId)?.Count ?? 0;
                positionViewModel.Candidates.Add(new ResultCandidateViewModel
                {
                    CandidateId = candidate.CandidateId,
                    FullName = candidate.FullName,
                    PartyName = candidate.PartyName,
                    Course = candidate.Course,
                    YearLevel = candidate.YearLevel,
                    PhotoPath = candidate.PhotoPath,
                    Votes = count,
                    Percent = totalForPosition == 0 ? 0 : count * 100.0 / totalForPosition
                });
            }

            var ordered = positionViewModel.Candidates
                .OrderByDescending(c => c.Votes)
                .ThenBy(c => c.FullName)
                .ToList();

            for (var i = 0; i < ordered.Count; i++)
                ordered[i].Rank = i + 1;

            positionViewModel.Candidates = ordered;
            model.Positions.Add(positionViewModel);
        }

        return model;
    }
}
