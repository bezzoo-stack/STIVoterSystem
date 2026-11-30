using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using STI_VoterSystem.Data;
using STI_VoterSystem.Helpers;
using STI_VoterSystem.ViewModels;

namespace STI_VoterSystem.Controllers;

/// <summary>Public pages for viewing candidates (no login required).</summary>
public class CandidatesController : Controller
{
    private readonly ApplicationDbContext _context;

    public CandidatesController(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<IActionResult> Index()
    {
        var election = await _context.ElectionSettings
            .OrderByDescending(e => e.ElectionId)
            .FirstOrDefaultAsync();

        var activePositions = await _context.Positions
            .Include(p => p.Candidates.Where(c => c.IsActive))
            .Where(p => p.IsActive)
            .OrderBy(p => p.PositionId)
            .ToListAsync();

        var model = new PublicCandidatesViewModel
        {
            Groups = activePositions.Select(p => new CandidateGroupVm
            {
                PositionId = p.PositionId,
                PositionName = p.PositionName,
                Description = p.Description,
                Candidates = p.Candidates.Select(MapCandidate).ToList()
            }).ToList(),
            IsElectionOpen = election?.IsOpen(DateTime.Now) ?? false,
            ElectionName = election?.ElectionName ?? "Student Council Election",
            StartDate = election?.StartDate,
            EndDate = election?.EndDate
        };

        return View(model);
    }

    public async Task<IActionResult> Details(int id)
    {
        var candidate = await _context.Candidates
            .Include(c => c.Position)
            .FirstOrDefaultAsync(c => c.CandidateId == id);

        if (candidate == null)
            return NotFound();

        return View(MapCandidate(candidate));
    }

    private static CandidateVm MapCandidate(Models.Candidate c) => new()
    {
        CandidateId = c.CandidateId,
        PositionId = c.PositionId,
        PositionName = c.Position.PositionName,
        FullName = c.FullName,
        StudentId = c.StudentId,
        PartyName = c.PartyName,
        YearLevel = c.YearLevel,
        Course = c.Course,
        PhotoPath = c.PhotoPath,
        Platform = c.Platform,
        IsActive = c.IsActive
    };
}