using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using STI_VoterSystem.Data;
using STI_VoterSystem.Helpers;
using STI_VoterSystem.Services;
using STI_VoterSystem.ViewModels;

namespace STI_VoterSystem.Controllers;

[Authorize(Roles = "Student")]
public class StudentController : Controller
{
    private readonly ApplicationDbContext _context;

    public StudentController(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<IActionResult> Dashboard()
    {
        var userId = User.GetUserId();
        var user = await _context.Users.FirstOrDefaultAsync(u => u.UserId == userId);
        if (user == null)
            return RedirectToAction("Logout", "Account");

        var election = await _context.ElectionSettings
            .OrderByDescending(e => e.ElectionId)
            .FirstOrDefaultAsync();

        var now = DateTime.Now;

        var registeredProgram = HttpContext.Session.GetString(SessionKeys.StudentProgram);
        var registeredYearLevel = HttpContext.Session.GetString(SessionKeys.StudentYearLevel);

        var model = new StudentDashboardViewModel
        {
            FullName = user.FullName,
            StudentId = user.StudentId,
            Email = user.Email,
            Course = string.IsNullOrWhiteSpace(registeredProgram) ? user.Course : registeredProgram,
            YearLevel = string.IsNullOrWhiteSpace(registeredYearLevel) ? user.YearLevel : registeredYearLevel,
            HasVoted = user.HasVoted,
            VotedAt = await _context.Votes
                .Where(v => v.UserId == userId)
                .Select(v => (DateTime?)v.VotedAt)
                .FirstOrDefaultAsync() ?? null,
            ElectionName = election?.ElectionName ?? "Student Council Election",
            ElectionStatus = Display.ElectionStatus(election, now),
            VotingDeadline = election?.EndDate,
            IsElectionOpen = election?.IsOpen(now) ?? false
        };

        return View(model);
    }

    public async Task<IActionResult> Status()
    {
        var userId = User.GetUserId();
        var user = await _context.Users.FirstOrDefaultAsync(u => u.UserId == userId);
        if (user == null)
            return RedirectToAction("Logout", "Account");

        var model = new StudentStatusViewModel
        {
            FullName = user.FullName,
            StudentId = user.StudentId,
            HasVoted = user.HasVoted,
            VotedAt = await _context.Votes
                .Where(v => v.UserId == userId)
                .Select(v => (DateTime?)v.VotedAt)
                .FirstOrDefaultAsync() ?? null
        };

        return View(model);
    }
}