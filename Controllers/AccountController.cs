using System.Globalization;
using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using STI_VoterSystem.Data;
using STI_VoterSystem.Helpers;
using STI_VoterSystem.Models;
using STI_VoterSystem.Services;
using STI_VoterSystem.ViewModels;

namespace STI_VoterSystem.Controllers;

public class AccountController : Controller
{
    private readonly ApplicationDbContext _context;
    private readonly IPasswordService _passwordService;
    private readonly IAuditService _audit;

    public AccountController(
        ApplicationDbContext context,
        IPasswordService passwordService,
        IAuditService audit)
    {
        _context = context;
        _passwordService = passwordService;
        _audit = audit;
    }

    [HttpGet]
    public IActionResult Login(string? returnUrl = null)
    {
        // Already signed in? Go straight to the correct dashboard.
        if (User.Identity?.IsAuthenticated == true)
            return RedirectToDashboard(User.GetUserRole());

        ViewData["ReturnUrl"] = returnUrl;
        return View(new LoginViewModel());
    }

    [HttpPost]
    [EnableRateLimiting("login")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Login(LoginViewModel model, string? returnUrl = null)
    {
        if (model is null)
            return BadRequest();

        if (!ModelState.IsValid)
            return View(model);

        var identifier = model.StudentId.Trim();
        var user = await _context.Users.FirstOrDefaultAsync(u =>
            u.StudentId == identifier || u.Email == identifier);

        if (user == null || !_passwordService.Verify(user.PasswordHash, model.Password))
        {
            if (user?.Role == "Admin")
            {
                await _audit.RecordAsync(
                    "Admin login failed",
                    "User",
                    user.UserId.ToString(CultureInfo.InvariantCulture),
                    $"Failed sign-in for {identifier}.",
                    user.UserId,
                    user.FullName);
            }

            ModelState.AddModelError(string.Empty, "Invalid Student ID or password.");
            return View(model);
        }

        if (!user.IsActive)
        {
            ModelState.AddModelError(string.Empty, "Your account has been deactivated.");
            return View(model);
        }

        // Students must appear in the official student master list before they
        // can continue to the one-time password flow.
        RegisteredStudent? registeredStudent = null;
        if (user.Role == "Student")
        {
            var normalizedName = StudentNameNormalizer.Normalize(user.FullName);
            registeredStudent = await _context.RegisteredStudents
                .FirstOrDefaultAsync(r => r.NormalizedName == normalizedName);

            if (registeredStudent == null)
            {
                ModelState.AddModelError(string.Empty,
                    "You are not in the official student list. Please contact the administrator.");
                return View(model);
            }
        }

        // Students must also present the single-use code issued by the election committee.
        if (user.Role == "Student")
        {
            var otp = model.OneTimePassword?.Trim();
            var hasActiveOtp = !string.IsNullOrWhiteSpace(user.OneTimePasswordHash)
                && user.OneTimePasswordExpiresAt.HasValue
                && user.OneTimePasswordExpiresAt.Value > DateTime.Now;

            if (!hasActiveOtp)
            {
                ModelState.AddModelError(nameof(model.OneTimePassword),
                    "Your one-time password is missing or expired. Ask the election committee to issue a new one.");
                return View(model);
            }

            if (string.IsNullOrWhiteSpace(otp) || !_passwordService.Verify(user.OneTimePasswordHash!, otp))
            {
                ModelState.AddModelError(nameof(model.OneTimePassword), "Invalid one-time password.");
                return View(model);
            }

            user.OneTimePasswordHash = null;
            user.OneTimePasswordExpiresAt = null;
            await _context.SaveChangesAsync();

            HttpContext.Session.SetString(SessionKeys.StudentProgram, registeredStudent!.Program);
            HttpContext.Session.SetString(SessionKeys.StudentYearLevel, registeredStudent.YearLevel);
        }

        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, user.UserId.ToString(CultureInfo.InvariantCulture)),
            new(ClaimTypes.Name, user.FullName),
            new("StudentId", user.StudentId),
            new(ClaimTypes.Email, user.Email),
            new(ClaimTypes.Role, user.Role)
        };

        var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
        var principal = new ClaimsPrincipal(identity);

        await HttpContext.SignInAsync(
            CookieAuthenticationDefaults.AuthenticationScheme,
            principal,
            new AuthenticationProperties
            {
                IsPersistent = model.RememberMe,
                ExpiresUtc = DateTimeOffset.UtcNow.AddHours(8)
            });

        if (user.Role == "Admin")
        {
            await _audit.RecordAsync(
                "Admin login",
                "User",
                user.UserId.ToString(CultureInfo.InvariantCulture),
                "Administrator signed in.",
                user.UserId,
                user.FullName);
        }

        if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
            return Redirect(returnUrl);

        return RedirectToDashboard(user.Role);
    }

    // ==================== Forgot Password ====================

    [HttpGet]
    public IActionResult ForgotPassword()
    {
        if (User.Identity?.IsAuthenticated == true)
            return RedirectToDashboard(User.GetUserRole());

        return View(new ForgotPasswordViewModel());
    }

    [HttpPost]
    [EnableRateLimiting("login")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ForgotPassword(ForgotPasswordViewModel model)
    {
        if (!ModelState.IsValid)
            return View(model);

        var user = await _context.Users.FirstOrDefaultAsync(u =>
            u.StudentId == model.StudentId.Trim() && u.Email == model.Email.Trim());

        // Always show the same outcome regardless of whether the account
        // exists - never reveal whether a Student ID / email combination is
        // registered.
        if (user == null)
        {
            TempData["Info"] = "If that Student ID and email match a registered account, a reset link will be sent to that email address.";
            return RedirectToAction(nameof(Login));
        }

        // This project has no email/messaging service, so a real reset link
        // cannot be emailed. Instruct the student to have the elections
        // committee (admin) issue a manual password reset instead.
        TempData["Info"] = "A password reset link was not sent because STI has no outbound email service. Please visit the IT/Elections Help Desk so the committee can reset your password.";
        return RedirectToAction(nameof(Login));
    }

    // ==================== Change Password ====================

    [HttpGet]
    [Authorize]
    public IActionResult ChangePassword()
    {
        return View(new ChangePasswordViewModel());
    }

    [HttpPost]
    [Authorize]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ChangePassword(ChangePasswordViewModel model)
    {
        if (model is null)
            return BadRequest();

        if (!ModelState.IsValid)
            return View(model);

        var userId = User.GetUserId();
        var user = await _context.Users.FirstOrDefaultAsync(u => u.UserId == userId);
        if (user == null)
            return RedirectToAction(nameof(Logout));

        if (!_passwordService.Verify(user.PasswordHash, model.CurrentPassword))
        {
            ModelState.AddModelError(nameof(model.CurrentPassword), "Your current password is incorrect.");
            return View(model);
        }

        if (_passwordService.Verify(user.PasswordHash, model.NewPassword))
        {
            ModelState.AddModelError(nameof(model.NewPassword), "Your new password must be different from your current password.");
            return View(model);
        }

        user.PasswordHash = _passwordService.Hash(model.NewPassword);
        await _context.SaveChangesAsync();

        await _audit.RecordAsync("Password changed", "User", user.UserId.ToString(CultureInfo.InvariantCulture));

        TempData["Success"] = "Your password has been changed successfully.";
        return RedirectToDashboard(user.Role);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize]
    public async Task<IActionResult> Logout()
    {
        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        return RedirectToAction("Index", "Home");
    }

    [HttpGet]
    public IActionResult AccessDenied()
    {
        var role = User.GetUserRole();
        if (role == "Student")
            ViewData["RedirectUrl"] = Url.Action("Dashboard", "Student");
        else if (role == "Admin")
            ViewData["RedirectUrl"] = Url.Action("Dashboard", "Admin");

        return View();
    }

    private RedirectToActionResult RedirectToDashboard(string role)
        => role switch
        {
            "Admin" => RedirectToAction("Dashboard", "Admin"),
            _ => RedirectToAction("Dashboard", "Student")
        };
}