using System.Data;
using System.Globalization;
using System.Security.Cryptography;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using STI_VoterSystem.Data;
using STI_VoterSystem.Helpers;
using STI_VoterSystem.Models;
using STI_VoterSystem.Services;
using STI_VoterSystem.ViewModels;

namespace STI_VoterSystem.Controllers;

[Authorize(Roles = "Admin")]
public class AdminController : Controller
{
    private readonly ApplicationDbContext _context;
    private readonly IPasswordService _passwordService;
    private readonly IWebHostEnvironment _env;
    private readonly IStudentImportService _studentImportService;
    private readonly IAuditService _audit;

    public AdminController(
        ApplicationDbContext context,
        IPasswordService passwordService,
        IWebHostEnvironment env,
        IStudentImportService studentImportService,
        IAuditService audit)
    {
        _context = context;
        _passwordService = passwordService;
        _env = env;
        _studentImportService = studentImportService;
        _audit = audit;
    }

    // ==================== Dashboard ====================

    [HttpGet]
    public async Task<IActionResult> Dashboard()
    {
        var now = DateTime.Now;
        var election = await _context.GetCurrentElectionAsync();

        var totalStudents = await _context.Users.CountAsync(u => u.Role == "Student");
        var totalVoted = await _context.Users
            .CountAsync(u => u.Role == "Student" && u.HasVoted);
        var totalNotVoted = totalStudents - totalVoted;

        var registeredPrograms = await _context.RegisteredStudents
            .GroupBy(r => r.Program)
            .Select(g => new AdminRegisteredProgramViewModel
            {
                Program = g.Key,
                Count = g.Count()
            })
            .OrderBy(r => r.Program)
            .ToListAsync();

        var model = new AdminDashboardViewModel
        {
            TotalStudents = totalStudents,
            TotalVoted = totalVoted,
            TotalNotVoted = totalNotVoted,
            TurnoutPercent = totalStudents == 0 ? 0 : (decimal)totalVoted * 100 / totalStudents,
            TotalCandidates = await _context.Candidates.CountAsync(),
            TotalPositions = await _context.Positions.CountAsync(),
            TotalRegisteredStudents = registeredPrograms.Sum(r => r.Count),
            RegisteredPrograms = registeredPrograms,
            ElectionName = election?.ElectionName ?? "No election configured",
            ElectionStatus = Display.ElectionStatus(election, now),
            StartDate = election?.StartDate,
            EndDate = election?.EndDate
        };

        return View(model);
    }

    // ==================== Official Student List ====================

    [HttpGet]
    public async Task<IActionResult> ImportStudents()
    {
        return View(new AdminImportStudentsViewModel
        {
            FilePath = DefaultStudentsPath,
            RegisteredCount = await _context.RegisteredStudents.CountAsync(),
            Students = await LoadRegisteredStudentsAsync()
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ImportStudents(AdminImportStudentsViewModel model)
    {
        if (model is null)
            return BadRequest();

        model.RegisteredCount = await _context.RegisteredStudents.CountAsync();
        model.Students = await LoadRegisteredStudentsAsync();

        if (string.IsNullOrWhiteSpace(model.FilePath))
        {
            ModelState.AddModelError(nameof(model.FilePath), "Enter the path to the master student list.");
            return View(model);
        }

        try
        {
            var result = _studentImportService.Import(model.FilePath);

            model.Imported = result.Imported;
            model.SkippedBlankRows = result.SkippedBlankRows;
            model.SkippedDuplicates = result.SkippedDuplicates;
            model.RegisteredCount = await _context.RegisteredStudents.CountAsync();
            model.Students = await LoadRegisteredStudentsAsync();

            await _audit.RecordAsync(
                "Student list imported",
                "RegisteredStudent",
                null,
                $"{result.Imported} added, {result.SkippedDuplicates} duplicate(s), {result.SkippedBlankRows} blank row(s) skipped. Source: {model.FilePath}");

            TempData["Success"] =
                $"Student list imported: {result.Imported} new student(s) added, " +
                $"{result.SkippedDuplicates} duplicate(s) and {result.SkippedBlankRows} blank row(s) skipped.";
        }
        catch (FileNotFoundException)
        {
            ModelState.AddModelError(nameof(model.FilePath), "The file was not found at the specified path.");
        }
        catch (Exception ex)
        {
            ModelState.AddModelError(string.Empty, $"The student list could not be imported: {ex.Message}");
        }

        return View(model);
    }

    private async Task<List<AdminRegisteredStudentRowViewModel>> LoadRegisteredStudentsAsync()
    {
        return await _context.RegisteredStudents
            .OrderBy(r => r.FullName)
            .Select(r => new AdminRegisteredStudentRowViewModel
            {
                Id = r.Id,
                FullName = r.FullName,
                Program = r.Program,
                YearLevel = r.YearLevel
            })
            .ToListAsync();
    }

    // ==================== Students ====================

    [HttpGet]
    public async Task<IActionResult> Students(string? search, string? filter)
    {
        search = search?.Trim() ?? string.Empty;
        filter = string.IsNullOrEmpty(filter) ? "All" : filter;

        var query = _context.Users
            .Where(u => u.Role == "Student")
            .AsQueryable();

        if (!string.IsNullOrEmpty(search))
            query = query.Where(u =>
                u.StudentId.Contains(search) ||
                u.FullName.Contains(search) ||
                u.Email.Contains(search));

        query = filter switch
        {
            "Voted" => query.Where(u => u.HasVoted),
            "Not Voted" => query.Where(u => !u.HasVoted),
            "Active" => query.Where(u => u.IsActive),
            "Inactive" => query.Where(u => !u.IsActive),
            "Graduating" => WhereGraduating(query),
            _ => query
        };

        var students = await query
            .OrderBy(u => u.StudentId)
            .ToListAsync();

        var model = new AdminStudentsViewModel
        {
            Students = students.Select(MapStudent).ToList(),
            Search = search,
            Filter = filter
        };

        return View(model);
    }

    [HttpGet]
    public async Task<IActionResult> StudentDetails(int id)
    {
        var user = await _context.Users
            .Include(u => u.Votes)
            .FirstOrDefaultAsync(u => u.UserId == id && u.Role == "Student");

        if (user == null)
            return NotFound();

        ViewBag.VotedAt = user.Votes.Count > 0
            ? user.Votes.OrderBy(v => v.VotedAt).First().VotedAt
            : (DateTime?)null;

        return View(MapStudent(user));
    }

    [HttpGet]
    public async Task<IActionResult> AddStudent()
    {
        return View(new AdminStudentFormViewModel());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AddStudent(AdminStudentFormViewModel model)
    {
        if (model is null)
            return BadRequest();

        if (!ModelState.IsValid)
            return View(model);

        if (await _context.Users.AnyAsync(u => u.StudentId == model.StudentId.Trim()))
        {
            ModelState.AddModelError(nameof(model.StudentId), "This Student ID is already registered.");
            return View(model);
        }

        if (await _context.Users.AnyAsync(u => u.Email == model.Email.Trim()))
        {
            ModelState.AddModelError(nameof(model.Email), "This email address is already registered.");
            return View(model);
        }

        if (string.IsNullOrWhiteSpace(model.Password) || model.Password.Length < 8)
        {
            ModelState.AddModelError(nameof(model.Password), "Password must be at least 8 characters long.");
            return View(model);
        }

        _context.Users.Add(new User
        {
            StudentId = model.StudentId.Trim(),
            FullName = model.FullName.Trim(),
            Email = model.Email.Trim(),
            PasswordHash = _passwordService.Hash(model.Password),
            Role = "Student",
            Course = model.Course?.Trim() ?? string.Empty,
            YearLevel = model.YearLevel?.Trim() ?? string.Empty,
            IsActive = model.IsActive,
            HasVoted = false,
            CreatedAt = DateTime.Now
        });

        await _context.SaveChangesAsync();
        await _audit.RecordAsync("Student created", "User", model.StudentId.Trim(), model.FullName.Trim());
        TempData["Success"] = "Student account created successfully. Issue a one-time password before the student logs in.";
        return RedirectToAction(nameof(Students));
    }

    [HttpGet]
    public async Task<IActionResult> EditStudent(int id)
    {
        var user = await _context.Users.FirstOrDefaultAsync(u => u.UserId == id && u.Role == "Student");
        if (user == null)
            return NotFound();

        return View(new AdminStudentFormViewModel
        {
            UserId = user.UserId,
            StudentId = user.StudentId,
            FullName = user.FullName,
            Email = user.Email,
            Course = user.Course,
            YearLevel = user.YearLevel,
            IsActive = user.IsActive
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> EditStudent(AdminStudentFormViewModel model)
    {
        if (model is null)
            return BadRequest();

        var user = await _context.Users.FirstOrDefaultAsync(u => u.UserId == model.UserId && u.Role == "Student");
        if (user == null)
            return NotFound();

        if (ModelState.IsValid
            && !string.IsNullOrWhiteSpace(model.Password)
            && model.Password.Length < 8)
        {
            ModelState.AddModelError(nameof(model.Password), "Password must be at least 8 characters long.");
        }

        if (!ModelState.IsValid)
            return View(model);

        var studentIdChanged = user.StudentId != model.StudentId.Trim();
        var emailChanged = user.Email != model.Email.Trim();

        if (studentIdChanged && await _context.Users.AnyAsync(u => u.StudentId == model.StudentId.Trim()))
            ModelState.AddModelError(nameof(model.StudentId), "This Student ID is already registered.");

        if (emailChanged && await _context.Users.AnyAsync(u => u.Email == model.Email.Trim()))
            ModelState.AddModelError(nameof(model.Email), "This email address is already registered.");

        if (!ModelState.IsValid)
            return View(model);

        user.StudentId = model.StudentId.Trim();
        user.FullName = model.FullName.Trim();
        user.Email = model.Email.Trim();
        user.Course = model.Course?.Trim() ?? string.Empty;
        user.YearLevel = model.YearLevel?.Trim() ?? string.Empty;
        user.IsActive = model.IsActive;

        if (!string.IsNullOrWhiteSpace(model.Password))
            user.PasswordHash = _passwordService.Hash(model.Password);

        await _context.SaveChangesAsync();
        await _audit.RecordAsync("Student updated", "User", user.UserId.ToString(CultureInfo.InvariantCulture), user.FullName);
        TempData["Success"] = "Student account updated successfully.";
        return RedirectToAction(nameof(Students));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ToggleStudent(int id)
    {
        var user = await _context.Users.FirstOrDefaultAsync(u => u.UserId == id && u.Role == "Student");
        if (user == null)
            return NotFound();

        user.IsActive = !user.IsActive;
        await _context.SaveChangesAsync();
        await _audit.RecordAsync(
            user.IsActive ? "Student activated" : "Student deactivated",
            "User",
            user.UserId.ToString(CultureInfo.InvariantCulture),
            user.FullName);
        TempData["Success"] = user.IsActive
            ? "Student account activated."
            : "Student account deactivated.";
        return RedirectToAction(nameof(Students));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> IssueStudentOtp(int id)
    {
        var user = await _context.Users.FirstOrDefaultAsync(u => u.UserId == id && u.Role == "Student");
        if (user == null)
            return NotFound();

        var code = RandomNumberGenerator.GetInt32(0, 1_000_000).ToString("D6", CultureInfo.InvariantCulture);
        var expiresAt = DateTime.Now.AddHours(24);

        user.OneTimePasswordHash = _passwordService.Hash(code);
        user.OneTimePasswordExpiresAt = expiresAt;
        await _context.SaveChangesAsync();

        await _audit.RecordAsync(
            "One-time password issued",
            "User",
            user.UserId.ToString(CultureInfo.InvariantCulture),
            user.FullName);

        TempData["Success"] =
            $"One-time password for {user.FullName} ({user.StudentId}): {code}. " +
            $"Valid until {expiresAt:MMMM d, yyyy h:mm tt} and can be used only once.";
        return RedirectToAction(nameof(Students));
    }

    // ==================== Password Reset ====================

    [HttpGet]
    public async Task<IActionResult> ResetStudentPassword(int id)
    {
        var user = await _context.Users.FirstOrDefaultAsync(u => u.UserId == id && u.Role == "Student");
        if (user == null)
            return NotFound();

        return View(new AdminResetPasswordViewModel
        {
            UserId = user.UserId,
            StudentId = user.StudentId,
            FullName = user.FullName
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ResetStudentPassword(AdminResetPasswordViewModel model)
    {
        if (model is null)
            return BadRequest();

        var user = await _context.Users.FirstOrDefaultAsync(u => u.UserId == model.UserId && u.Role == "Student");
        if (user == null)
            return NotFound();

        if (!ModelState.IsValid)
            return View(model);

        user.PasswordHash = _passwordService.Hash(model.NewPassword);
        await _context.SaveChangesAsync();

        await _audit.RecordAsync(
            "Student password reset",
            "User",
            user.UserId.ToString(CultureInfo.InvariantCulture),
            user.FullName);

        TempData["Success"] = $"Password reset for {user.FullName} ({user.StudentId}).";
        return RedirectToAction(nameof(Students));
    }

    // ==================== CSV Export ====================

    [HttpGet]
    public async Task<IActionResult> ExportStudentsCsv(string? search, string? filter)
    {
        search = search?.Trim() ?? string.Empty;
        filter = string.IsNullOrEmpty(filter) ? "All" : filter;

        var query = _context.Users
            .Where(u => u.Role == "Student")
            .AsQueryable();

        if (!string.IsNullOrEmpty(search))
            query = query.Where(u =>
                u.StudentId.Contains(search) ||
                u.FullName.Contains(search) ||
                u.Email.Contains(search));

        query = filter switch
        {
            "Voted" => query.Where(u => u.HasVoted),
            "Not Voted" => query.Where(u => !u.HasVoted),
            "Active" => query.Where(u => u.IsActive),
            "Inactive" => query.Where(u => !u.IsActive),
            "Graduating" => WhereGraduating(query),
            _ => query
        };

        var rows = await query
            .OrderBy(u => u.StudentId)
            .Select(u => new
            {
                u.StudentId,
                u.FullName,
                u.Email,
                u.Course,
                u.YearLevel,
                u.IsActive,
                u.HasVoted,
                u.CreatedAt,
                VotedAt = u.Votes.OrderBy(v => v.VotedAt).Select(v => (DateTime?)v.VotedAt).FirstOrDefault()
            })
            .ToListAsync();

        var lines = new List<string>
        {
            Csv.Row("Student ID", "Full Name", "Email", "Course", "Year Level",
                    "Account Status", "Voting Status", "Voted At", "Registered")
        };

        foreach (var r in rows)
        {
            lines.Add(Csv.Row(
                r.StudentId,
                r.FullName,
                r.Email,
                r.Course,
                r.YearLevel,
                r.IsActive ? "Active" : "Inactive",
                r.HasVoted ? "Voted" : "Not Voted",
                r.VotedAt?.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture) ?? "",
                r.CreatedAt.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)));
        }

        return File(Csv.ToUtf8(lines), "text/csv",
            $"students_{DateTime.Now:yyyyMMdd_HHmmss}.csv");
    }

    [HttpGet]
    public async Task<IActionResult> ExportResultsCsv()
    {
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

        var lines = new List<string>
        {
            Csv.Row("Position", "Rank", "Candidate", "Party", "Course", "Year Level", "Votes", "Percentage")
        };

        foreach (var position in positions)
        {
            var positionVotes = votes.Where(v => v.PositionId == position.PositionId).ToList();
            var totalForPosition = positionVotes.Sum(v => v.Count);

            var ordered = candidates
                .Where(c => c.PositionId == position.PositionId)
                .Select(c => new
                {
                    c.FullName,
                    c.PartyName,
                    c.Course,
                    c.YearLevel,
                    Votes = positionVotes.FirstOrDefault(v => v.CandidateId == c.CandidateId)?.Count ?? 0
                })
                .OrderByDescending(c => c.Votes)
                .ThenBy(c => c.FullName)
                .ToList();

            for (var i = 0; i < ordered.Count; i++)
            {
                var c = ordered[i];
                var percent = totalForPosition == 0 ? 0 : c.Votes * 100.0 / totalForPosition;

                lines.Add(Csv.Row(
                    position.PositionName,
                    (i + 1).ToString(CultureInfo.InvariantCulture),
                    c.FullName,
                    c.PartyName,
                    c.Course,
                    c.YearLevel,
                    c.Votes.ToString(CultureInfo.InvariantCulture),
                    percent.ToString("0.00", CultureInfo.InvariantCulture)));
            }
        }

        return File(Csv.ToUtf8(lines), "text/csv",
            $"results_{DateTime.Now:yyyyMMdd_HHmmss}.csv");
    }

    // ==================== Candidates ====================
    [HttpGet]
    public async Task<IActionResult> Candidates(string? search, string? positionId)
    {
        search = search?.Trim() ?? string.Empty;

        var query = _context.Candidates.Include(c => c.Position).AsQueryable();

        if (!string.IsNullOrEmpty(search))
            query = query.Where(c =>
                c.FullName.Contains(search) ||
                c.PartyName.Contains(search) ||
                c.Position.PositionName.Contains(search) ||
                (c.Course != null && c.Course.Contains(search)));

        if (int.TryParse(positionId, out var posId) && posId > 0)
            query = query.Where(c => c.PositionId == posId);

        var candidates = await query.OrderBy(c => c.PositionId).ThenBy(c => c.FullName).ToListAsync();

        ViewBag.Positions = await GetPositionOptionsAsync();
        ViewBag.SelectedPosition = positionId;
        ViewBag.Search = search;

        return View(candidates);
    }

    [HttpGet]
    public async Task<IActionResult> AddCandidate()
    {
        var model = new CandidateFormViewModel
        {
            Positions = await GetPositionOptionsAsync(),
            RegisteredStudents = await GetRegisteredStudentOptionsAsync()
        };
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AddCandidate(CandidateFormViewModel model)
    {
        if (model is null)
            return BadRequest();

        model.Positions = await GetPositionOptionsAsync();
        model.RegisteredStudents = await GetRegisteredStudentOptionsAsync();

        if (!ModelState.IsValid)
            return View(model);

        if (string.IsNullOrWhiteSpace(model.StudentId))
        {
            ModelState.AddModelError(nameof(model.StudentId), "Student ID is required.");
            return View(model);
        }

        var registeredStudent = await ResolveRegisteredStudentAsync(model.RegisteredStudentId, model.FullName);
        if (registeredStudent == null)
        {
            ModelState.AddModelError(nameof(model.FullName),
                "This person is not in the official student list and cannot be a candidate.");
            return View(model);
        }

        if (await _context.Candidates.AnyAsync(c =>
                c.RegisteredStudentId == registeredStudent.Id &&
                c.PositionId == model.PositionId))
        {
            ModelState.AddModelError(nameof(model.RegisteredStudentId),
                "This student is already a candidate for the selected position.");
            return View(model);
        }

        if (model.Photo != null && model.Photo.Length > 0 && !ValidatePhoto(model.Photo, out var photoError))
        {
            ModelState.AddModelError(nameof(model.Photo), photoError!);
            return View(model);
        }

        var candidate = new Candidate
        {
            PositionId = model.PositionId,
            FullName = registeredStudent.FullName,
            StudentId = model.StudentId.Trim(),
            RegisteredStudentId = registeredStudent.Id,
            PartyName = model.PartyName?.Trim() ?? string.Empty,
            Course = model.Course?.Trim() ?? string.Empty,
            YearLevel = model.YearLevel?.Trim() ?? string.Empty,
            Platform = model.Platform?.Trim() ?? string.Empty,
            IsActive = model.IsActive
        };

        if (model.Photo != null && model.Photo.Length > 0)
            candidate.PhotoPath = await SavePhotoAsync(model.Photo);

        _context.Candidates.Add(candidate);
        await _context.SaveChangesAsync();
        await _audit.RecordAsync("Candidate added", "Candidate", candidate.CandidateId.ToString(CultureInfo.InvariantCulture), candidate.FullName);

        TempData["Success"] = "Candidate added successfully.";
        return RedirectToAction(nameof(Candidates));
    }

    [HttpGet]
    public async Task<IActionResult> EditCandidate(int id)
    {
        var candidate = await _context.Candidates.FirstOrDefaultAsync(c => c.CandidateId == id);
        if (candidate == null)
            return NotFound();

        var registeredStudentId = candidate.RegisteredStudentId;
        if (!registeredStudentId.HasValue)
        {
            var normalizedName = StudentNameNormalizer.Normalize(candidate.FullName);
            registeredStudentId = await _context.RegisteredStudents
                .Where(r => r.NormalizedName == normalizedName)
                .Select(r => (int?)r.Id)
                .FirstOrDefaultAsync();
        }

        return View(new CandidateFormViewModel
        {
            CandidateId = candidate.CandidateId,
            PositionId = candidate.PositionId,
            FullName = candidate.FullName,
            StudentId = candidate.StudentId,
            RegisteredStudentId = registeredStudentId,
            PartyName = candidate.PartyName,
            Course = candidate.Course,
            YearLevel = candidate.YearLevel,
            ExistingPhotoPath = candidate.PhotoPath,
            Platform = candidate.Platform,
            IsActive = candidate.IsActive,
            Positions = await GetPositionOptionsAsync(),
            RegisteredStudents = await GetRegisteredStudentOptionsAsync()
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> EditCandidate(CandidateFormViewModel model)
    {
        if (model is null)
            return BadRequest();

        var candidate = await _context.Candidates.FirstOrDefaultAsync(c => c.CandidateId == model.CandidateId);
        if (candidate == null)
            return NotFound();

        model.Positions = await GetPositionOptionsAsync();
        model.RegisteredStudents = await GetRegisteredStudentOptionsAsync();
        if (!ModelState.IsValid)
            return View(model);

        var registeredStudent = await ResolveRegisteredStudentAsync(model.RegisteredStudentId, model.FullName);
        if (registeredStudent == null)
        {
            ModelState.AddModelError(nameof(model.FullName),
                "This person is not in the official student list and cannot be a candidate.");
            return View(model);
        }

        if (await _context.Candidates.AnyAsync(c =>
                c.RegisteredStudentId == registeredStudent.Id &&
                c.PositionId == model.PositionId &&
                c.CandidateId != model.CandidateId))
        {
            ModelState.AddModelError(nameof(model.RegisteredStudentId),
                "This student is already a candidate for the selected position.");
            return View(model);
        }

        candidate.PositionId = model.PositionId;
        candidate.FullName = registeredStudent.FullName;
        candidate.StudentId = model.StudentId.Trim();
        candidate.RegisteredStudentId = registeredStudent.Id;
        candidate.PartyName = model.PartyName?.Trim() ?? string.Empty;
        candidate.Course = model.Course?.Trim() ?? string.Empty;
        candidate.YearLevel = model.YearLevel?.Trim() ?? string.Empty;
        candidate.Platform = model.Platform?.Trim() ?? string.Empty;
        candidate.IsActive = model.IsActive;

        if (model.Photo != null && model.Photo.Length > 0)
        {
            if (!ValidatePhoto(model.Photo, out var photoError))
            {
                ModelState.AddModelError(nameof(model.Photo), photoError!);
                return View(model);
            }

            DeletePhoto(candidate.PhotoPath);
            candidate.PhotoPath = await SavePhotoAsync(model.Photo);
        }

        await _context.SaveChangesAsync();
        await _audit.RecordAsync("Candidate updated", "Candidate", candidate.CandidateId.ToString(CultureInfo.InvariantCulture), candidate.FullName);
        TempData["Success"] = "Candidate updated successfully.";
        return RedirectToAction(nameof(Candidates));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteCandidate(int id)
    {
        var candidate = await _context.Candidates.FirstOrDefaultAsync(c => c.CandidateId == id);
        if (candidate == null)
            return NotFound();

        if (await _context.Votes.AnyAsync(v => v.CandidateId == id))
        {
            TempData["Error"] = "This candidate has already received votes and cannot be deleted.";
            return RedirectToAction(nameof(Candidates));
        }

        DeletePhoto(candidate.PhotoPath);
        _context.Candidates.Remove(candidate);
        await _context.SaveChangesAsync();
        await _audit.RecordAsync("Candidate deleted", "Candidate", id.ToString(CultureInfo.InvariantCulture), candidate.FullName);
        TempData["Success"] = "Candidate deleted successfully.";
        return RedirectToAction(nameof(Candidates));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ToggleCandidate(int id)
    {
        var candidate = await _context.Candidates.FirstOrDefaultAsync(c => c.CandidateId == id);
        if (candidate == null)
            return NotFound();

        candidate.IsActive = !candidate.IsActive;
        await _context.SaveChangesAsync();
        await _audit.RecordAsync(
            candidate.IsActive ? "Candidate activated" : "Candidate deactivated",
            "Candidate",
            candidate.CandidateId.ToString(CultureInfo.InvariantCulture),
            candidate.FullName);
        TempData["Success"] = candidate.IsActive
            ? "Candidate activated."
            : "Candidate deactivated.";
        return RedirectToAction(nameof(Candidates));
    }

    // ==================== Positions ====================

    [HttpGet]
    public async Task<IActionResult> Positions()
    {
        var positions = await _context.Positions
            .Select(p => new AdminPositionRowViewModel
            {
                PositionId = p.PositionId,
                PositionName = p.PositionName,
                Description = p.Description,
                IsActive = p.IsActive,
                CandidateCount = p.Candidates.Count(),
                VoteCount = p.Votes.Count()
            })
            .OrderBy(p => p.PositionId)
            .ToListAsync();

        return View(new AdminPositionsViewModel { Positions = positions });
    }

    [HttpGet]
    public IActionResult AddPosition() => View(new PositionFormViewModel());

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AddPosition(PositionFormViewModel model)
    {
        if (model is null)
            return BadRequest();

        if (!ModelState.IsValid)
            return View(model);

        if (await _context.Positions.AnyAsync(p => p.PositionName == model.PositionName.Trim()))
        {
            ModelState.AddModelError(nameof(model.PositionName), "A position with this name already exists.");
            return View(model);
        }

        var position = new Position
        {
            PositionName = model.PositionName.Trim(),
            Description = model.Description?.Trim() ?? string.Empty,
            MaxVotes = 1,
            IsActive = model.IsActive
        };
        _context.Positions.Add(position);

        await _context.SaveChangesAsync();
        await _audit.RecordAsync("Position added", "Position", position.PositionId.ToString(CultureInfo.InvariantCulture), position.PositionName);
        TempData["Success"] = "Position added successfully.";
        return RedirectToAction(nameof(Positions));
    }

    [HttpGet]
    public async Task<IActionResult> EditPosition(int id)
    {
        var pos = await _context.Positions.FirstOrDefaultAsync(p => p.PositionId == id);
        if (pos == null)
            return NotFound();

        return View(new PositionFormViewModel
        {
            PositionId = pos.PositionId,
            PositionName = pos.PositionName,
            Description = pos.Description,
            MaxVotes = pos.MaxVotes,
            IsActive = pos.IsActive
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> EditPosition(PositionFormViewModel model)
    {
        if (model is null)
            return BadRequest();

        var pos = await _context.Positions.FirstOrDefaultAsync(p => p.PositionId == model.PositionId);
        if (pos == null)
            return NotFound();

        if (!ModelState.IsValid)
            return View(model);

        if (await _context.Positions.AnyAsync(p => p.PositionName == model.PositionName.Trim() && p.PositionId != model.PositionId))
        {
            ModelState.AddModelError(nameof(model.PositionName), "A position with this name already exists.");
            return View(model);
        }

        pos.PositionName = model.PositionName.Trim();
        pos.Description = model.Description?.Trim() ?? string.Empty;
        pos.MaxVotes = 1;
        pos.IsActive = model.IsActive;

        await _context.SaveChangesAsync();
        await _audit.RecordAsync("Position updated", "Position", pos.PositionId.ToString(CultureInfo.InvariantCulture), pos.PositionName);
        TempData["Success"] = "Position updated successfully.";
        return RedirectToAction(nameof(Positions));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeletePosition(int id)
    {
        var pos = await _context.Positions.FirstOrDefaultAsync(p => p.PositionId == id);
        if (pos == null)
            return NotFound();

        if (await _context.Votes.AnyAsync(v => v.PositionId == id))
        {
            TempData["Error"] = "This position already has votes and cannot be deleted.";
            return RedirectToAction(nameof(Positions));
        }

        if (await _context.Candidates.AnyAsync(c => c.PositionId == id))
        {
            TempData["Error"] = "Please delete or move the candidates under this position first.";
            return RedirectToAction(nameof(Positions));
        }

        _context.Positions.Remove(pos);
        await _context.SaveChangesAsync();
        await _audit.RecordAsync("Position deleted", "Position", id.ToString(CultureInfo.InvariantCulture), pos.PositionName);
        TempData["Success"] = "Position deleted successfully.";
        return RedirectToAction(nameof(Positions));
    }

    // ==================== Election ====================

    [HttpGet]
    public async Task<IActionResult> Election()
    {
        return View(await BuildElectionViewModelAsync());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CreateElection(ElectionFormViewModel model)
    {
        if (model is null)
            return BadRequest();

        if (!ModelState.IsValid)
            return View("Election", await BuildElectionViewModelAsync());

        if (model.EndDate <= model.StartDate)
        {
            TempData["Error"] = "End date must be after the start date.";
            return RedirectToAction(nameof(Election));
        }

        if (model.IsActive)
            await DeactivateOtherElectionsAsync();

        var election = new ElectionSetting
        {
            ElectionName = model.ElectionName.Trim(),
            Description = model.Description?.Trim() ?? string.Empty,
            StartDate = model.StartDate,
            EndDate = model.EndDate,
            IsActive = model.IsActive
        };
        _context.ElectionSettings.Add(election);

        await _context.SaveChangesAsync();
        await _audit.RecordAsync("Election created", "Election", election.ElectionId.ToString(CultureInfo.InvariantCulture), election.ElectionName);
        TempData["Success"] = "Election created successfully.";
        return RedirectToAction(nameof(Election));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdateElection(ElectionFormViewModel model)
    {
        if (model is null)
            return BadRequest();

        var election = await _context.ElectionSettings.FirstOrDefaultAsync(e => e.ElectionId == model.ElectionId);
        if (election == null)
            return NotFound();

        if (election.IsArchived)
        {
            TempData["Error"] = "Archived elections can no longer be edited.";
            return RedirectToAction(nameof(Election));
        }

        if (!ModelState.IsValid)
            return View("Election", await BuildElectionViewModelAsync());

        if (model.EndDate <= model.StartDate)
        {
            TempData["Error"] = "End date must be after the start date.";
            return RedirectToAction(nameof(Election));
        }

        if (model.IsActive && !election.IsActive)
            await DeactivateOtherElectionsAsync(election.ElectionId);

        election.ElectionName = model.ElectionName.Trim();
        election.Description = model.Description?.Trim() ?? string.Empty;
        election.StartDate = model.StartDate;
        election.EndDate = model.EndDate;
        election.IsActive = model.IsActive;

        await _context.SaveChangesAsync();
        await _audit.RecordAsync("Election updated", "Election", election.ElectionId.ToString(CultureInfo.InvariantCulture), election.ElectionName);
        TempData["Success"] = "Election updated successfully.";
        return RedirectToAction(nameof(Election));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ActivateElection(int id)
    {
        var election = await _context.ElectionSettings.FirstOrDefaultAsync(e => e.ElectionId == id);
        if (election == null)
            return NotFound();

        if (election.IsArchived)
        {
            TempData["Error"] = "Archived elections can no longer be activated.";
            return RedirectToAction(nameof(Election));
        }

        await DeactivateOtherElectionsAsync(election.ElectionId);
        election.IsActive = true;
        await _context.SaveChangesAsync();
        await _audit.RecordAsync("Election activated", "Election", election.ElectionId.ToString(CultureInfo.InvariantCulture), election.ElectionName);
        TempData["Success"] = "Election activated successfully.";
        return RedirectToAction(nameof(Election));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeactivateElection(int id)
    {
        var election = await _context.ElectionSettings.FirstOrDefaultAsync(e => e.ElectionId == id);
        if (election == null)
            return NotFound();

        election.IsActive = false;
        await _context.SaveChangesAsync();
        await _audit.RecordAsync("Election deactivated", "Election", election.ElectionId.ToString(CultureInfo.InvariantCulture), election.ElectionName);
        TempData["Success"] = "Election deactivated successfully.";
        return RedirectToAction(nameof(Election));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ArchiveElection(int id)
    {
        var election = await _context.ElectionSettings.FirstOrDefaultAsync(e => e.ElectionId == id);
        if (election == null)
            return NotFound();

        if (election.IsArchived)
        {
            TempData["Error"] = "This election is already archived.";
            return RedirectToAction(nameof(Election));
        }

        var archivedAt = DateTime.Now;
        var graduates = await BuildGraduatingStudentSnapshotAsync(election.ElectionId, archivedAt);

        var staleGraduates = await _context.ElectionGraduates
            .Where(g => g.ElectionId == election.ElectionId)
            .ToListAsync();
        if (staleGraduates.Count > 0)
            _context.ElectionGraduates.RemoveRange(staleGraduates);

        election.IsActive = false;
        election.IsArchived = true;
        election.ArchivedAt = archivedAt;

        _context.ElectionGraduates.AddRange(graduates);
        await _context.SaveChangesAsync();
        await _audit.RecordAsync(
            "Election archived",
            "Election",
            election.ElectionId.ToString(CultureInfo.InvariantCulture),
            $"{election.ElectionName}; {graduates.Count} graduating student(s) archived.");

        TempData["Success"] =
            $"Election ended and archived. {graduates.Count} graduating student(s) saved to the archive.";
        return RedirectToAction(nameof(ElectionGraduates), new { id = election.ElectionId });
    }

    [HttpGet]
    public async Task<IActionResult> ElectionGraduates(int id)
    {
        var election = await _context.ElectionSettings
            .Include(e => e.Graduates)
            .FirstOrDefaultAsync(e => e.ElectionId == id);

        if (election == null)
            return NotFound();

        return View(new AdminElectionGraduatesViewModel
        {
            ElectionId = election.ElectionId,
            ElectionName = election.ElectionName,
            ArchivedAt = election.ArchivedAt,
            Graduates = election.Graduates
                .OrderBy(g => g.FullName)
                .Select(g => new AdminElectionGraduateRowViewModel
                {
                    StudentId = g.StudentId,
                    FullName = g.FullName,
                    Email = g.Email,
                    Course = g.Course,
                    Program = g.Program,
                    YearLevel = g.YearLevel
                })
                .ToList()
        });
    }

    [HttpGet]
    public async Task<IActionResult> ExportElectionGraduatesCsv(int id)
    {
        var election = await _context.ElectionSettings
            .Include(e => e.Graduates)
            .FirstOrDefaultAsync(e => e.ElectionId == id);

        if (election == null)
            return NotFound();

        var lines = new List<string>
        {
            Csv.Row("Student ID", "Full Name", "Email", "Course", "Program", "Year Level", "Archived")
        };

        foreach (var g in election.Graduates.OrderBy(g => g.FullName))
        {
            lines.Add(Csv.Row(
                g.StudentId,
                g.FullName,
                g.Email,
                g.Course,
                g.Program,
                g.YearLevel,
                g.ArchivedAt.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture)));
        }

        return File(Csv.ToUtf8(lines), "text/csv",
            $"graduated_students_{DateTime.Now:yyyyMMdd_HHmmss}.csv");
    }

    // ==================== Voting Monitor ====================

    [HttpGet]
    public async Task<IActionResult> VotingMonitor(string? search, string? filter)
    {
        search = search?.Trim() ?? string.Empty;
        filter = string.IsNullOrEmpty(filter) ? "All" : filter;

        var totalStudents = await _context.Users.CountAsync(u => u.Role == "Student");
        var totalVoted = await _context.Users.CountAsync(u => u.Role == "Student" && u.HasVoted);

        var query = _context.Users
            .Where(u => u.Role == "Student")
            .AsQueryable();

        if (!string.IsNullOrEmpty(search))
            query = query.Where(u =>
                u.StudentId.Contains(search) ||
                u.FullName.Contains(search) ||
                u.Email.Contains(search));

        query = filter switch
        {
            "Voted" => query.Where(u => u.HasVoted),
            "Not Voted" => query.Where(u => !u.HasVoted),
            _ => query
        };

        var students = await query.OrderBy(u => u.StudentId).ToListAsync();

        var model = new VotingMonitorViewModel
        {
            TotalStudents = totalStudents,
            TotalVoted = totalVoted,
            TotalNotVoted = totalStudents - totalVoted,
            TurnoutPercent = totalStudents == 0 ? 0 : (decimal)totalVoted * 100 / totalStudents,
            Students = students.Select(MapStudent).ToList(),
            Search = search,
            Filter = filter
        };

        return View(model);
    }

    // ==================== Results ====================

    [HttpGet]
    public async Task<IActionResult> Results()
    {
        var election = await _context.GetCurrentElectionAsync();
        var model = await ResultsBuilder.BuildAsync(_context, election, onlyActiveCandidates: false);
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> PublishResults(int id)
    {
        var election = await _context.ElectionSettings.FirstOrDefaultAsync(e => e.ElectionId == id);
        if (election == null)
            return NotFound();

        if (election.IsArchived)
        {
            TempData["Error"] = "Archived elections cannot be published.";
            return RedirectToAction(nameof(Results));
        }

        election.ResultsPublished = true;
        await _context.SaveChangesAsync();
        await _audit.RecordAsync("Results published", "Election", election.ElectionId.ToString(CultureInfo.InvariantCulture), election.ElectionName);
        TempData["Success"] = "Results are now visible to the public, even while voting is open.";
        return RedirectToAction(nameof(Results));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> UnpublishResults(int id)
    {
        var election = await _context.ElectionSettings.FirstOrDefaultAsync(e => e.ElectionId == id);
        if (election == null)
            return NotFound();

        election.ResultsPublished = false;
        await _context.SaveChangesAsync();
        await _audit.RecordAsync("Results unpublished", "Election", election.ElectionId.ToString(CultureInfo.InvariantCulture), election.ElectionName);
        TempData["Success"] = "Public results are hidden while voting is open.";
        return RedirectToAction(nameof(Results));
    }

    // ==================== Settings ====================

    [HttpGet]
    public async Task<IActionResult> Settings()
    {
        var election = await _context.GetCurrentElectionAsync();

        var system = await _context.SystemSettings
            .OrderBy(s => s.SystemSettingId)
            .FirstOrDefaultAsync();

        ViewBag.Election = election;
        ViewBag.ElectionStatus = Display.ElectionStatus(election, DateTime.Now);
        ViewBag.SiteUrl = system?.SiteUrl ?? "http://localhost:5000";
        return View();
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdateSiteUrl(string siteUrl)
    {
        siteUrl = siteUrl?.Trim() ?? string.Empty;

        if (siteUrl.Length == 0 || siteUrl.Length > 200
            || !Uri.TryCreate(siteUrl, UriKind.Absolute, out var uri)
            || (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps))
        {
            TempData["Error"] = "Enter a valid site URL starting with http:// or https://.";
            return RedirectToAction(nameof(Settings));
        }

        var setting = await _context.SystemSettings
            .OrderBy(s => s.SystemSettingId)
            .FirstOrDefaultAsync();

        if (setting == null)
        {
            _context.SystemSettings.Add(new SystemSetting { SiteUrl = siteUrl });
        }
        else
        {
            setting.SiteUrl = siteUrl;
            setting.UpdatedAt = DateTime.Now;
        }

        await _context.SaveChangesAsync();
        await _audit.RecordAsync("Site URL updated", "SystemSetting", null, siteUrl);
        TempData["Success"] = "Site URL updated successfully.";
        return RedirectToAction(nameof(Settings));
    }

    // ==================== Audit Log ====================

    [HttpGet]
    public async Task<IActionResult> AuditLogs(string? search, string? action, int page = 1)
    {
        search = search?.Trim() ?? string.Empty;
        action = string.IsNullOrEmpty(action) ? "All" : action;
        const int pageSize = 50;
        if (page < 1)
            page = 1;

        var query = _context.AuditLogs.AsQueryable();

        if (!string.IsNullOrEmpty(search))
        {
            query = query.Where(a =>
                a.Action.Contains(search) ||
                (a.ActorName != null && a.ActorName.Contains(search)) ||
                (a.EntityId != null && a.EntityId.Contains(search)) ||
                (a.Details != null && a.Details.Contains(search)));
        }

        if (action != "All")
            query = query.Where(a => a.Action == action);

        var total = await query.CountAsync();

        var entries = await query
            .OrderByDescending(a => a.CreatedAt)
            .ThenByDescending(a => a.AuditLogId)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(a => new AdminAuditLogRowViewModel
            {
                AuditLogId = a.AuditLogId,
                Action = a.Action,
                EntityType = a.EntityType,
                EntityId = a.EntityId,
                Details = a.Details,
                ActorName = a.ActorName,
                IpAddress = a.IpAddress,
                CreatedAt = a.CreatedAt
            })
            .ToListAsync();

        var model = new AdminAuditLogsViewModel
        {
            Entries = entries,
            Search = search,
            Action = action,
            Page = page,
            PageSize = pageSize,
            TotalCount = total,
            Actions = await _context.AuditLogs
                .Select(a => a.Action)
                .Distinct()
                .OrderBy(a => a)
                .ToListAsync()
        };

        return View(model);
    }

    [HttpGet]
    public async Task<IActionResult> ExportAuditLogsCsv()
    {
        var entries = await _context.AuditLogs
            .OrderByDescending(a => a.CreatedAt)
            .Take(5000)
            .ToListAsync();

        var lines = new List<string>
        {
            Csv.Row("Timestamp", "Action", "Actor", "Entity Type", "Entity ID", "Details", "IP Address")
        };

        foreach (var entry in entries)
        {
            lines.Add(Csv.Row(
                entry.CreatedAt.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture),
                entry.Action,
                entry.ActorName ?? string.Empty,
                entry.EntityType ?? string.Empty,
                entry.EntityId ?? string.Empty,
                entry.Details ?? string.Empty,
                entry.IpAddress ?? string.Empty));
        }

        return File(Csv.ToUtf8(lines), "text/csv", $"audit_log_{DateTime.Now:yyyyMMdd_HHmmss}.csv");
    }

    // ==================== Private helpers ====================

    private static readonly string[] AllowedPhotoExtensions = { ".jpg", ".jpeg", ".png", ".gif", ".webp" };

    private static readonly string[] AllowedPhotoContentTypes =
    {
        "image/jpeg", "image/png", "image/gif", "image/webp"
    };

    private const long MaxPhotoBytes = 3 * 1024 * 1024;

    private static bool ValidatePhoto(IFormFile photo, out string? error)
    {
        error = null;

        if (photo.Length > MaxPhotoBytes)
        {
            error = "The photo must be 3 MB or smaller.";
            return false;
        }

        var extension = Path.GetExtension(photo.FileName);
        if (!AllowedPhotoExtensions.Contains(extension, StringComparer.OrdinalIgnoreCase))
        {
            error = "Only JPG, PNG, GIF, or WEBP images are allowed.";
            return false;
        }

        if (!AllowedPhotoContentTypes.Contains(photo.ContentType ?? string.Empty, StringComparer.OrdinalIgnoreCase))
        {
            error = "The uploaded file is not a supported image.";
            return false;
        }

        return true;
    }

    private async Task DeactivateOtherElectionsAsync(int? exceptElectionId = null)
    {
        var others = await _context.ElectionSettings
            .Where(e => e.IsActive && !e.IsArchived &&
                        (!exceptElectionId.HasValue || e.ElectionId != exceptElectionId.Value))
            .ToListAsync();

        foreach (var other in others)
            other.IsActive = false;
    }

    private static string DefaultStudentsPath =>
        Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),
            "Downloads",
            "Students_Master.xls");

    private static AdminStudentRowViewModel MapStudent(User u)
    {
        var votedAt = u.Votes.Count > 0 ? u.Votes.OrderBy(v => v.VotedAt).First().VotedAt : (DateTime?)null;
        var hasActiveOtp = !string.IsNullOrWhiteSpace(u.OneTimePasswordHash)
            && u.OneTimePasswordExpiresAt.HasValue
            && u.OneTimePasswordExpiresAt.Value > DateTime.Now;

        return new AdminStudentRowViewModel
        {
            UserId = u.UserId,
            StudentId = u.StudentId,
            FullName = u.FullName,
            Email = u.Email,
            Course = u.Course,
            YearLevel = u.YearLevel,
            IsActive = u.IsActive,
            HasVoted = u.HasVoted,
            VotedAt = votedAt,
            HasActiveOtp = hasActiveOtp,
            OtpExpiresAt = hasActiveOtp ? u.OneTimePasswordExpiresAt : null,
            CreatedAt = u.CreatedAt
        };
    }

    private async Task<List<PositionOptionVm>> GetPositionOptionsAsync()
        => await _context.Positions
            .OrderBy(p => p.PositionId)
            .Select(p => new PositionOptionVm { PositionId = p.PositionId, PositionName = p.PositionName })
            .ToListAsync();

    private async Task<List<RegisteredStudentOptionVm>> GetRegisteredStudentOptionsAsync()
        => await _context.RegisteredStudents
            .OrderBy(r => r.FullName)
            .Select(r => new RegisteredStudentOptionVm
            {
                Id = r.Id,
                FullName = r.FullName,
                Program = r.Program,
                YearLevel = r.YearLevel,
                NormalizedName = r.NormalizedName
            })
            .ToListAsync();

    private async Task<RegisteredStudent?> ResolveRegisteredStudentAsync(int? registeredStudentId, string? fullName)
    {
        if (registeredStudentId.HasValue && registeredStudentId.Value > 0)
        {
            return await _context.RegisteredStudents
                .FirstOrDefaultAsync(r => r.Id == registeredStudentId.Value);
        }

        var normalizedName = StudentNameNormalizer.Normalize(fullName);
        if (string.IsNullOrWhiteSpace(normalizedName))
            return null;

        return await _context.RegisteredStudents
            .FirstOrDefaultAsync(r => r.NormalizedName == normalizedName);
    }

    private async Task<string> SavePhotoAsync(IFormFile photo)
    {
        var folder = Path.Combine(_env.WebRootPath, "images", "candidates");
        Directory.CreateDirectory(folder);

        var extension = Path.GetExtension(photo.FileName);
        if (string.IsNullOrEmpty(extension)) extension = ".jpg";

        var fileName = $"candidate_{Guid.NewGuid():N}{extension}";
        var filePath = Path.Combine(folder, fileName);

        await using (var stream = new FileStream(filePath, FileMode.Create))
        {
            await photo.CopyToAsync(stream);
        }

        return $"/images/candidates/{fileName}";
    }

    private void DeletePhoto(string? path)
    {
        if (string.IsNullOrEmpty(path))
            return;

        var relativePath = path.TrimStart('/').Replace('/', Path.DirectorySeparatorChar);
        var fullPath = Path.Combine(_env.WebRootPath, relativePath);

        if (Path.GetFullPath(fullPath).StartsWith(Path.GetFullPath(_env.WebRootPath), StringComparison.OrdinalIgnoreCase)
            && System.IO.File.Exists(fullPath))
        {
            System.IO.File.Delete(fullPath);
        }
    }

    private async Task<AdminElectionViewModel> BuildElectionViewModelAsync()
    {
        var elections = await _context.ElectionSettings
            .OrderByDescending(e => e.ElectionId)
            .Select(e => new ElectionFormViewModel
            {
                ElectionId = e.ElectionId,
                ElectionName = e.ElectionName,
                Description = e.Description,
                StartDate = e.StartDate,
                EndDate = e.EndDate,
                IsActive = e.IsActive,
                IsArchived = e.IsArchived,
                ArchivedAt = e.ArchivedAt,
                GraduateCount = e.Graduates.Count
            })
            .ToListAsync();

        return new AdminElectionViewModel { Elections = elections };
    }

    private static IQueryable<User> WhereGraduating(IQueryable<User> query)
        => query.Where(u =>
            EF.Functions.Like(u.YearLevel, "%4th%") ||
            EF.Functions.Like(u.YearLevel, "%fourth%") ||
            EF.Functions.Like(u.YearLevel, "%5th%") ||
            EF.Functions.Like(u.YearLevel, "%fifth%") ||
            EF.Functions.Like(u.YearLevel, "%12th%") ||
            EF.Functions.Like(u.YearLevel, "%twelfth%") ||
            EF.Functions.Like(u.YearLevel, "%grad%") ||
            u.YearLevel == "12" ||
            u.YearLevel.StartsWith("12Y") ||
            u.YearLevel.StartsWith("Grade 12") ||
            u.YearLevel.StartsWith('4') ||
            u.YearLevel.StartsWith('5'));

    private async Task<List<ElectionGraduate>> BuildGraduatingStudentSnapshotAsync(
        int electionId, DateTime archivedAt)
    {
        var users = await _context.Users
            .Where(u => u.Role == "Student")
            .ToListAsync();

        var registeredStudents = await _context.RegisteredStudents
            .ToListAsync();

        var graduates = new List<ElectionGraduate>();
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        foreach (var student in registeredStudents.Where(r => GraduationHelper.IsGraduatingYearLevel(r.YearLevel)))
        {
            if (string.IsNullOrWhiteSpace(student.NormalizedName) || !seen.Add(student.NormalizedName))
                continue;

            var account = users.FirstOrDefault(u =>
                StudentNameNormalizer.Normalize(u.FullName) == student.NormalizedName);

            graduates.Add(new ElectionGraduate
            {
                ElectionId = electionId,
                StudentId = account?.StudentId ?? string.Empty,
                FullName = account?.FullName ?? student.FullName,
                Email = account?.Email ?? string.Empty,
                Course = string.IsNullOrWhiteSpace(account?.Course) ? student.Program : account.Course,
                Program = student.Program,
                YearLevel = student.YearLevel,
                ArchivedAt = archivedAt
            });
        }

        foreach (var user in users.Where(u => GraduationHelper.IsGraduatingYearLevel(u.YearLevel)))
        {
            var normalizedName = StudentNameNormalizer.Normalize(user.FullName);
            if (string.IsNullOrWhiteSpace(normalizedName) || !seen.Add(normalizedName))
                continue;

            graduates.Add(new ElectionGraduate
            {
                ElectionId = electionId,
                StudentId = user.StudentId,
                FullName = user.FullName,
                Email = user.Email,
                Course = user.Course,
                Program = string.Empty,
                YearLevel = user.YearLevel,
                ArchivedAt = archivedAt
            });
        }

        return graduates
            .OrderBy(g => g.FullName)
            .ToList();
    }
}