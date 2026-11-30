using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using STI_VoterSystem.Data;
using STI_VoterSystem.Helpers;
using STI_VoterSystem.ViewModels;

namespace STI_VoterSystem.Controllers;

public class HomeController : Controller
{
    private readonly ApplicationDbContext _context;

    public HomeController(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<IActionResult> Index()
    {
        var election = await _context.ElectionSettings
            .OrderByDescending(e => e.ElectionId)
            .FirstOrDefaultAsync();

        var now = DateTime.Now;

        var totalStudents = await _context.Users.CountAsync(u => u.Role == "Student");
        var totalPositions = await _context.Positions.CountAsync(p => p.IsActive);
        var totalCandidates = await _context.Candidates.CountAsync(c => c.IsActive);

        var featured = await _context.Candidates
            .Include(c => c.Position)
            .Where(c => c.IsActive)
            .OrderBy(c => c.Position.PositionId)
            .Take(8)
            .ToListAsync();

        ViewBag.Election = election;
        ViewBag.ElectionStatus = Display.ElectionStatus(election, now);
        ViewBag.TotalStudents = totalStudents;
        ViewBag.TotalPositions = totalPositions;
        ViewBag.TotalCandidates = totalCandidates;
        ViewBag.FeaturedCandidates = featured;

        return View();
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error() => View();

    // Public, read-only aggregate results. No candidate details and no
    // student-level data are exposed - only counts, percentages and ranks.
    public async Task<IActionResult> Results()
    {
        var now = DateTime.Now;
        var election = await _context.ElectionSettings
            .OrderByDescending(e => e.ElectionId)
            .FirstOrDefaultAsync();

        var positions = await _context.Positions
            .Where(p => p.IsActive)
            .OrderBy(p => p.PositionId)
            .ToListAsync();

        var positionIds = positions.Select(p => p.PositionId).ToList();

        var votes = await _context.Votes
            .Where(v => positionIds.Contains(v.PositionId))
            .GroupBy(v => new { v.PositionId, v.CandidateId })
            .Select(g => new { g.Key.PositionId, g.Key.CandidateId, Count = g.Count() })
            .ToListAsync();

        var candidates = await _context.Candidates
            .Where(c => positionIds.Contains(c.PositionId))
            .ToListAsync();

        var model = new ResultsViewModel
        {
            ElectionName = election?.ElectionName ?? "Election Results",
            ElectionStatus = Helpers.Display.ElectionStatus(election, now),
            TotalStudents = await _context.Users.CountAsync(u => u.Role == "Student"),
            TotalVotes = votes.Sum(v => v.Count),
            Positions = new List<ResultPositionViewModel>()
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
                    Votes = count,
                    Percent = totalForPosition == 0 ? 0 : count * 100.0 / totalForPosition
                });
            }

            var ordered = positionViewModel.Candidates
                .OrderByDescending(c => c.Votes)
                .ToList();

            for (var i = 0; i < ordered.Count; i++)
                ordered[i].Rank = i + 1;

            positionViewModel.Candidates = ordered;

            model.Positions.Add(positionViewModel);
        }

        return View(model);
    }

    public IActionResult ErrorCode(int code)
    {
        ViewBag.StatusCode = code;
        return View("StatusCode");
    }
}