using System.Diagnostics.CodeAnalysis;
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

    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var election = await _context.GetCurrentElectionAsync();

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
    [AcceptVerbs("GET", "POST", "PUT", "PATCH", "DELETE", "HEAD", "OPTIONS")]
    [SuppressMessage("Security", "CA5395:Miss HttpVerb attribute for action methods", Justification = "Exception re-execution preserves the original request method, so this endpoint must accept every verb.")]
    public IActionResult Error() => View();

    // Public, read-only aggregate results. No student-level data is exposed -
    // only counts, percentages and ranks. Candidate tallies stay hidden while
    // voting is open unless an administrator explicitly publishes them.
    [HttpGet]
    public async Task<IActionResult> Results()
    {
        var election = await _context.GetCurrentElectionAsync();
        var model = await ResultsBuilder.BuildAsync(_context, election, onlyActiveCandidates: true);

        if (model.IsElectionOpen && !model.ResultsPublished)
        {
            model.ResultsHidden = true;
            model.Positions.Clear();
            model.TotalVotes = 0;
        }

        return View(model);
    }

    [AcceptVerbs("GET", "POST", "PUT", "PATCH", "DELETE", "HEAD", "OPTIONS")]
    [SuppressMessage("Security", "CA5395:Miss HttpVerb attribute for action methods", Justification = "Status-code re-execution preserves the original request method, so this endpoint must accept every verb.")]
    public IActionResult ErrorCode(int code)
    {
        ViewBag.StatusCode = code;
        return View("StatusCode");
    }
}