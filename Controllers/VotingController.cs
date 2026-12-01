using System.Security.Cryptography;
using System.Text.Json;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using STI_VoterSystem.Data;
using STI_VoterSystem.Helpers;
using STI_VoterSystem.Services;
using STI_VoterSystem.ViewModels;

namespace STI_VoterSystem.Controllers;

[Authorize(Roles = "Student")]
public class VotingController : Controller
{
    private const string BallotTempKey = "PendingBallot";
    private const string SuccessTempKey = "VoteSuccess";

    private readonly ApplicationDbContext _context;

    public VotingController(ApplicationDbContext context)
    {
        _context = context;
    }

    // ------------------- Ballot -------------------

    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var userId = User.GetUserId();
        var (ok, redirect, error) = await VerifyCanVoteAsync(userId);
        if (!ok)
            return ComputeRedirect(redirect, error);

        var election = await GetActiveElectionAsync();
        var positions = await _context.Positions
            .Include(p => p.Candidates.Where(c => c.IsActive))
            .Where(p => p.IsActive)
            .OrderBy(p => p.PositionId)
            .ToListAsync();

        var model = new BallotViewModel
        {
            ElectionName = election!.ElectionName,
            ElectionStatus = "OPEN",
            Positions = positions.Select(p => new BallotPositionViewModel
            {
                PositionId = p.PositionId,
                PositionName = p.PositionName,
                Description = p.Description,
                Candidates = p.Candidates.Select(c => new BallotCandidateViewModel
                {
                    CandidateId = c.CandidateId,
                    FullName = c.FullName,
                    Course = c.Course,
                    YearLevel = c.YearLevel,
                    PartyName = c.PartyName,
                    PhotoPath = c.PhotoPath,
                    Platform = c.Platform
                }).ToList()
            }).ToList()
        };

        // Restore a previously reviewed (but not yet submitted) ballot so the
        // "back to ballot" flow keeps the student's selections.
        var pending = ReadPendingSelections();
        ViewBag.PendingSelections = pending;

        return View(model);
    }

    // ------------------- Review (POST from ballot) -------------------

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Review(BallotSubmissionViewModel model)
    {
        if (model is null)
            return BadRequest();

        var userId = User.GetUserId();
        var (ok, redirect, error) = await VerifyCanVoteAsync(userId);
        if (!ok)
            return ComputeRedirect(redirect, error);

        // Keep a dictionary of position -> candidate in a validated state.
        var selections = ValidateSelections(model.Selections ?? new List<BallotSelectionViewModel>());
        if (selections == null)
        {
            TempData["Error"] = "Please select a candidate for every position before reviewing your ballot.";
            return RedirectToAction(nameof(Index));
        }

        // Persist the validated ballot so the review page (and final submission)
        // cannot be tampered with between requests.
        TempData[BallotTempKey] = JsonSerializer.Serialize(selections);

        var review = await BuildReviewAsync(selections);
        if (review == null)
        {
            TempData["Error"] = "No valid candidates were selected.";
            return RedirectToAction(nameof(Index));
        }

        return View(review);
    }

    // ------------------- Confirm & submit -------------------

    [HttpPost]
    [EnableRateLimiting("ballot")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Confirm()
    {
        var userId = User.GetUserId();
        var (ok, redirect, error) = await VerifyCanVoteAsync(userId);
        if (!ok)
            return ComputeRedirect(redirect, error);

        var raw = TempData[BallotTempKey] as string;
        if (string.IsNullOrEmpty(raw))
        {
            TempData["Error"] = "Your ballot has expired. Please start again.";
            return RedirectToAction(nameof(Index));
        }

        Dictionary<int, int>? selections;
        try
        {
            selections = JsonSerializer.Deserialize<Dictionary<int, int>>(raw);
        }
        catch (JsonException)
        {
            selections = null;
        }

        if (selections == null || selections.Count == 0)
        {
            TempData["Error"] = "Your ballot has expired. Please start again.";
            return RedirectToAction(nameof(Index));
        }

        // Re-validate every selection against the live database.
        var validated = await ValidateSelectionsAgainstDbAsync(selections);
        if (validated == null)
        {
            TempData["Error"] = "One or more candidates are no longer available. Please review your ballot.";
            return RedirectToAction(nameof(Index));
        }

        var election = await GetActiveElectionAsync();
        if (election == null || !election.IsOpen(DateTime.Now))
        {
            TempData["Error"] = "Voting is currently closed. Please check the election schedule.";
            return RedirectToAction("Dashboard", "Student");
        }

        // Atomic vote submission. No vote is partially saved if anything fails.
        await using var transaction = await _context.Database.BeginTransactionAsync();

        try
        {
            var user = await _context.Users.FirstAsync(u => u.UserId == userId);

            // Application-level duplicate protection.
            if (user.HasVoted || await _context.Votes.AnyAsync(v => v.UserId == userId))
            {
                await transaction.RollbackAsync();
                TempData["Error"] = "You have already voted. Each student may only vote once.";
                return RedirectToAction("Dashboard", "Student");
            }

            var now = DateTime.Now;
            foreach (var pair in validated)
            {
                _context.Votes.Add(new Models.Vote
                {
                    UserId = userId,
                    CandidateId = pair.Value,
                    PositionId = pair.Key,
                    VotedAt = now
                });
            }

            user.HasVoted = true;
            await _context.SaveChangesAsync();

            // Database-level duplicate protection (unique UserId+PositionId).
            await transaction.CommitAsync();

            TempData.Remove(BallotTempKey);
            TempData[SuccessTempKey] = JsonSerializer.Serialize(new VoteSuccessViewModel
            {
                VotedAt = now,
                ReferenceNumber = $"STI-{now:yyyy}-{RandomNumberGenerator.GetInt32(100000, 1000000):D6}",
                ElectionName = election.ElectionName
            });

            return RedirectToAction(nameof(Success));
        }
        catch (DbUpdateException)
        {
            // Unique constraint (UserId + PositionId) raised - a concurrent
            // duplicate submission was rejected by the database.
            await transaction.RollbackAsync();
            TempData["Error"] = "You have already voted. Each student may only vote once.";
            return RedirectToAction("Dashboard", "Student");
        }
        catch (Exception)
        {
            await transaction.RollbackAsync();
            TempData["Error"] = "An error occurred while submitting your vote. Please try again shortly.";
            return RedirectToAction(nameof(Index));
        }
    }

    [HttpGet]
    public IActionResult Success()
    {
        if (TempData[SuccessTempKey] is not string raw)
            return RedirectToAction("Dashboard", "Student");

        var model = JsonSerializer.Deserialize<VoteSuccessViewModel>(raw)
                    ?? new VoteSuccessViewModel();
        return View(model);
    }

    // ------------------- Helpers -------------------

    private Dictionary<int, int>? ReadPendingSelections()
    {
        var raw = TempData[BallotTempKey] as string;
        if (string.IsNullOrEmpty(raw))
            return null;

        try
        {
            return JsonSerializer.Deserialize<Dictionary<int, int>>(raw);
        }
        catch (JsonException)
        {
            return null;
        }
    }

    private Task<Models.ElectionSetting?> GetActiveElectionAsync()
        => _context.GetVotingElectionAsync();

    /// <summary>
    /// Returns (ok, redirectAction, error). When ok is false the caller must
    /// redirect using <see cref="ComputeRedirect"/>.
    /// </summary>
    private async Task<(bool ok, string? redirect, string? error)> VerifyCanVoteAsync(int userId)
    {
        var user = await _context.Users.AsNoTracking().FirstOrDefaultAsync(u => u.UserId == userId);
        if (user == null)
            return (false, "Logout", null);

        if (!user.IsActive)
            return (false, "Logout", "Your account has been deactivated. Please contact the administration.");

        if (user.Role != "Student")
            return (false, "Dashboard", null);

        if (user.HasVoted || await _context.Votes.AnyAsync(v => v.UserId == userId))
            return (false, "Dashboard", "You have already voted.");

        var election = await GetActiveElectionAsync();
        if (election == null || !election.IsOpen(DateTime.Now))
            return (false, "Dashboard", "Voting is currently closed. Please check the election schedule.");

        return (true, null, null);
    }

    private RedirectToActionResult ComputeRedirect(string? redirect, string? error)
    {
        if (!string.IsNullOrEmpty(error))
            TempData["Error"] = error;

        return redirect switch
        {
            "Logout" => RedirectToAction("Logout", "Account"),
            _ => RedirectToAction("Dashboard", "Student")
        };
    }

    /// <summary>
    /// Validates the raw ballot: every active position must have exactly one
    /// active candidate selected. Returns a position->candidate map, or null.
    /// </summary>
    private Dictionary<int, int>? ValidateSelections(List<BallotSelectionViewModel> selections)
    {
        var distinct = selections
            .Where(s => s.PositionId > 0 && s.CandidateId.HasValue)
            .GroupBy(s => s.PositionId)
            .ToDictionary(g => g.Key, g => g.First());

        // Candidate ids must be real and belong to the supplied position.
        var validCandidates = _context.Candidates
            .Where(c => c.IsActive)
            .AsEnumerable() // small dataset - build the lookup in memory
            .Select(c => new { c.CandidateId, c.PositionId })
            .Where(c => distinct.ContainsKey(c.PositionId) && distinct[c.PositionId].CandidateId == c.CandidateId)
            .ToDictionary(c => c.PositionId, c => c.CandidateId);

        var activePositions = _context.Positions
            .Where(p => p.IsActive && p.Candidates.Any(c => c.IsActive))
            .Select(p => p.PositionId)
            .ToArray();

        foreach (var positionId in activePositions)
        {
            if (!validCandidates.ContainsKey(positionId))
                return null;
        }

        return validCandidates;
    }

    private async Task<Dictionary<int, int>?> ValidateSelectionsAgainstDbAsync(Dictionary<int, int> selections)
    {
        var result = new Dictionary<int, int>();
        foreach (var pair in selections)
        {
            var candidate = await _context.Candidates
                .AsNoTracking()
                .FirstOrDefaultAsync(c => c.CandidateId == pair.Value && c.PositionId == pair.Key && c.IsActive);

            if (candidate == null)
                return null;

            result[pair.Key] = candidate.CandidateId;
        }

        var activePositionIds = await _context.Positions
            .Where(p => p.IsActive && p.Candidates.Any(c => c.IsActive))
            .Select(p => p.PositionId)
            .ToListAsync();

        if (activePositionIds.Any(id => !result.ContainsKey(id)))
            return null;

        return result;
    }

    private async Task<ReviewViewModel?> BuildReviewAsync(Dictionary<int, int> selections)
    {
        var positions = await _context.Positions
            .Where(p => p.IsActive)
            .OrderBy(p => p.PositionId)
            .Select(p => new { p.PositionId, p.PositionName })
            .ToListAsync();

        var selectedPositionIds = selections.Keys.ToList();
        var selectedCandidateIds = selections.Values.ToList();
        var candidates = await _context.Candidates
            .Where(c => selectedPositionIds.Contains(c.PositionId) && selectedCandidateIds.Contains(c.CandidateId))
            .AsNoTracking()
            .ToListAsync();

        var items = new List<ReviewItemViewModel>();
        foreach (var pos in positions)
        {
            if (!selections.TryGetValue(pos.PositionId, out var candidateId))
                return null;

            var candidate = candidates.FirstOrDefault(c => c.CandidateId == candidateId);
            if (candidate == null)
                return null;

            items.Add(new ReviewItemViewModel
            {
                PositionId = pos.PositionId,
                PositionName = pos.PositionName,
                CandidateId = candidate.CandidateId,
                CandidateName = candidate.FullName
            });
        }

        var election = await GetActiveElectionAsync();
        return new ReviewViewModel
        {
            ElectionName = election?.ElectionName ?? "Student Council Election",
            Items = items
        };
    }
}