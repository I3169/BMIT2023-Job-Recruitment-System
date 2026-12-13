using System.Security.Claims;
using BMIT2023_As._Job_Recruitment_System.Models;
using BMIT2023_As._Job_Recruitment_System.Services;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Data.SqlClient;
using AppUser = BMIT2023_As._Job_Recruitment_System.Models.User;   // avoids clash with Controller.User

namespace BMIT2023_As._Job_Recruitment_System.Controllers;

/// <summary>Module 1: Security &amp; Authentication.</summary>
public class AccountController : Controller
{
    private const int MaxFailedAttempts = 3;
    private const int MaxOtpAttempts = 5;
    private static readonly TimeSpan LockoutDuration = TimeSpan.FromMinutes(15);
    private static readonly TimeSpan OtpLifetime = TimeSpan.FromMinutes(10);
    private static readonly TimeSpan ResetLifetime = TimeSpan.FromHours(1);

    private readonly DB _db;
    private readonly IPasswordHasher<AppUser> _hasher;
    private readonly IEmailSender _email;
    private readonly ICaptchaService _captcha;

    public AccountController(DB db, IPasswordHasher<AppUser> hasher, IEmailSender email, ICaptchaService captcha)
    {
        _db = db; _hasher = hasher; _email = email; _captcha = captcha;
    }

    // ---------------- Registration ----------------

    [HttpGet, AllowAnonymous]
    public IActionResult Register() => View(new RegisterVM());

    [HttpPost, AllowAnonymous, ValidateAntiForgeryToken]
    public async Task<IActionResult> Register(RegisterVM vm)
    {
        if (vm.Role is not ("JobSeeker" or "Employer"))
            ModelState.AddModelError(nameof(vm.Role), "Invalid account type.");
        if (vm.Role == "Employer" && string.IsNullOrWhiteSpace(vm.CompanyName))
            ModelState.AddModelError(nameof(vm.CompanyName), "Company name is required for employers.");

        if (!_captcha.Validate(Request.Form["CaptchaInput"]))
            ModelState.AddModelError(string.Empty, "Incorrect or expired CAPTCHA. Please try again.");

        var email = (vm.Email ?? "").Trim().ToLowerInvariant();
        if (await _db.Users.AnyAsync(u => u.Email == email))
            ModelState.AddModelError(nameof(vm.Email), "Email is already registered.");

        if (!ModelState.IsValid) return View(vm);

        var isEmployer = vm.Role == "Employer";
        // var user = new AppUser
        // {
        // UserID = await NextUserIdAsync(isEmployer ? "E" : "J"),
        // Name = vm.Name.Trim(),
        // Email = email,
        // Phone = vm.Phone,
        // Role = vm.Role,
        // CompanyName = isEmployer ? vm.CompanyName!.Trim() : "Not Applicable"
        // };
        // user.PasswordHash = _hasher.HashPassword(user, vm.Password);
        //
        // // employers also need a Company row, which the subscription module reads
        // if (isEmployer)
        // {
        // _db.Companies.Add(new Company
        // {
        // CompanyID = await NextCompanyIdAsync(),
        // CompanyName = user.CompanyName!,
        // OwnerUserID = user.UserID
        // });
        // }

        // Company and JobSeeker inherit User; create one account only.
        AppUser user = isEmployer
            ? new Company { CompanyName = vm.CompanyName!.Trim() }
            : new JobSeeker();
        user.Id = await NextUserIdAsync(isEmployer ? "E" : "J");
        user.Username = vm.Name.Trim();
        user.Email = email;
        user.Phone = vm.Phone;
        user.CreatedAt = DateTime.UtcNow;
        user.PasswordHash = _hasher.HashPassword(user, vm.Password);

        var otp = IssueOtp(user);
        _db.Users.Add(user);
        try
        {
            await _db.SaveChangesAsync();
        }
        catch (DbUpdateException ex) when (ex.InnerException is SqlException { Number: 2601 or 2627 })
        {
            // A concurrent registration may take the same email or ID.
            ModelState.AddModelError(string.Empty, "Email or account ID already exists. Please try again.");
            return View(vm);
        }

        await TrySendOtpEmailAsync(user, otp);
        return RedirectToAction(nameof(VerifyEmail), new { email });
    }

    // ---------------- Email verification (OTP) ----------------

    [HttpGet, AllowAnonymous]
    public IActionResult VerifyEmail(string email) => View(new VerifyOtpVM { Email = email });

    [HttpPost, AllowAnonymous, ValidateAntiForgeryToken]
    public async Task<IActionResult> VerifyEmail(VerifyOtpVM vm)
    {
        if (!ModelState.IsValid) return View(vm);

        var user = await _db.Users.FirstOrDefaultAsync(u => u.Email == vm.Email.Trim().ToLowerInvariant());
        if (user == null || user.EmailVerified || user.OtpExpiry == null)
        {
            ModelState.AddModelError(string.Empty, "Invalid or expired code. Request a new one.");
            return View(vm);
        }

        if (user.FailedOtpAttempts >= MaxOtpAttempts || user.OtpExpiry < DateTime.UtcNow)
        {
            ModelState.AddModelError(string.Empty, "This code has expired. Please request a new one.");
            return View(vm);
        }

        if (!SecurityHelper.HashMatches(vm.Code, user.OtpCodeHash))
        {
            user.FailedOtpAttempts++;
            await _db.SaveChangesAsync();
            ModelState.AddModelError(nameof(vm.Code), "Incorrect code.");
            return View(vm);
        }

        user.EmailVerified = true;
        user.OtpCodeHash = null; user.OtpExpiry = null; user.FailedOtpAttempts = 0;
        await _db.SaveChangesAsync();

        TempData["Info"] = "Email verified. You can now log in.";
        return RedirectToAction(nameof(Login));
    }

    [HttpPost, AllowAnonymous, ValidateAntiForgeryToken]
    public async Task<IActionResult> ResendOtp(string email)
    {
        var address = (email ?? string.Empty).Trim().ToLowerInvariant();
        var user = await _db.Users.FirstOrDefaultAsync(u => u.Email == address);
        var failed = false;

        // if (user != null && !user.EmailVerified)
        // Limit repeated emails and skip blocked accounts.
        if (user != null && !user.EmailVerified && !user.IsBlocked && CanIssueOtp(user))
        {
            var otp = IssueOtp(user);
            await _db.SaveChangesAsync();
            failed = !await TrySendOtpEmailAsync(user, otp);
        }

        if (!failed)
            TempData["Info"] = "If eligible, a code will be sent. Wait 30 seconds before requesting another.";

        return RedirectToAction(nameof(VerifyEmail), new { email = address });
    }

    // ---------------- Login / Logout ----------------

    [HttpGet, AllowAnonymous]
    public IActionResult Login(string? returnUrl = null) => View(new LoginVM { ReturnUrl = returnUrl });

    [HttpPost, AllowAnonymous, ValidateAntiForgeryToken]
    public async Task<IActionResult> Login(LoginVM vm)
    {
        if (!ModelState.IsValid) return View(vm);

        if (!_captcha.Validate(Request.Form["CaptchaInput"]))
        {
            ModelState.AddModelError(string.Empty, "Incorrect or expired CAPTCHA. Please try again.");
            return View(vm);
        }

        var key = vm.EmailOrUserID.Trim();
        var user = await _db.Users.FirstOrDefaultAsync(u => u.Id == key || u.Email == key.ToLowerInvariant());

        const string generic = "Invalid email, user ID or password.";
        if (user == null)
        {
            ModelState.AddModelError(string.Empty, generic);
            return View(vm);
        }

        // Login blocking
        if (user.LockoutEnd.HasValue && user.LockoutEnd > DateTime.UtcNow)
        {
            var mins = Math.Ceiling((user.LockoutEnd.Value - DateTime.UtcNow).TotalMinutes);
            ModelState.AddModelError(string.Empty, $"Account locked after too many failed attempts. Try again in {mins} minute(s) or reset your password.");
            return View(vm);
        }

        // var result = _hasher.VerifyHashedPassword(user, user.PasswordHash, vm.Password);
        // Existing demo accounts may have no valid password hash.
        var result = PasswordVerificationResult.Failed;
        if (!string.IsNullOrWhiteSpace(user.PasswordHash))
        {
            try { result = _hasher.VerifyHashedPassword(user, user.PasswordHash, vm.Password); }
            catch (FormatException) { }
        }
        if (result == PasswordVerificationResult.Failed)
        {
            user.FailedLoginAttempts++;
            if (user.FailedLoginAttempts >= MaxFailedAttempts)
            {
                user.LockoutEnd = DateTime.UtcNow.Add(LockoutDuration);
                user.FailedLoginAttempts = 0;
                await _db.SaveChangesAsync();
                ModelState.AddModelError(string.Empty, $"Too many failed attempts. Account locked for {LockoutDuration.TotalMinutes:0} minutes.");
            }
            else
            {
                await _db.SaveChangesAsync();
                ModelState.AddModelError(string.Empty, $"{generic} {MaxFailedAttempts - user.FailedLoginAttempts} attempt(s) remaining.");
            }
            return View(vm);
        }

        if (result == PasswordVerificationResult.SuccessRehashNeeded)
            user.PasswordHash = _hasher.HashPassword(user, vm.Password);

        // blocked by an admin (checked before anything is emailed)
        if (user.IsBlocked)
        {
            ModelState.AddModelError(string.Empty, "Your account has been blocked. Please contact support.");
            return View(vm);
        }

        if (!user.EmailVerified)
        {
            // Reuse a recently issued code rather than sending repeated emails.
            if (CanIssueOtp(user))
            {
                var otp = IssueOtp(user);
                await _db.SaveChangesAsync();
                if (await TrySendOtpEmailAsync(user, otp))
                    TempData["Info"] = "Please verify your email. We sent you a new code.";
            }
            else
                TempData["Info"] = "Please use the recent code or try resending shortly.";
            return RedirectToAction(nameof(VerifyEmail), new { email = user.Email });
        }

        user.FailedLoginAttempts = 0;
        user.LockoutEnd = null;
        await _db.SaveChangesAsync();

        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, user.Id),
            new(ClaimTypes.Name, user.Username),
            new(ClaimTypes.Email, user.Email),
            // Reject old cookies after a password change.
            new("PasswordVersion", SecurityHelper.Hash(user.PasswordHash)),
            new(ClaimTypes.Role, user.Role)   // "Admin", "Employer", "JobSeeker"
        };
        var principal = new ClaimsPrincipal(new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme));
        await HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, principal,
            new AuthenticationProperties
            {
                IsPersistent = vm.RememberMe,
                ExpiresUtc = DateTimeOffset.UtcNow.AddDays(vm.RememberMe ? 14 : 1)
            });

        if (!string.IsNullOrEmpty(vm.ReturnUrl) && Url.IsLocalUrl(vm.ReturnUrl))
            return Redirect(vm.ReturnUrl);

        return RedirectToAction("Index", "Home");
    }

    [HttpPost, Authorize, ValidateAntiForgeryToken]
    public async Task<IActionResult> Logout()
    {
        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        return RedirectToAction(nameof(Login));
    }

    [HttpGet, AllowAnonymous]
    public IActionResult AccessDenied() => View();

    // ---------------- Password recovery ----------------

    [HttpGet, AllowAnonymous]
    public IActionResult ForgotPassword() => View(new ForgotPasswordVM());

    [HttpPost, AllowAnonymous, ValidateAntiForgeryToken]
    public async Task<IActionResult> ForgotPassword(ForgotPasswordVM vm)
    {
        if (!ModelState.IsValid) return View(vm);

        var user = await _db.Users.FirstOrDefaultAsync(u => u.Email == vm.Email.Trim().ToLowerInvariant());
        // if (user != null && user.EmailVerified)
        // Avoid repeated reset emails in a short interval.
        if (user != null && user.EmailVerified &&
            (user.PasswordResetExpiry == null || user.PasswordResetExpiry <= DateTime.UtcNow.Add(ResetLifetime).AddSeconds(-30)))
        {
            var token = SecurityHelper.GenerateToken();
            user.PasswordResetTokenHash = SecurityHelper.Hash(token);
            user.PasswordResetExpiry = DateTime.UtcNow.Add(ResetLifetime);
            await _db.SaveChangesAsync();

            var link = Url.Action(nameof(ResetPassword), "Account", new { email = user.Email, token }, Request.Scheme);
            try
            {
                await _email.SendAsync(user.Email, "Reset your password",
                    $"<p>Hi {System.Net.WebUtility.HtmlEncode(user.Username)},</p>" +
                    $"<p>Click <a href=\"{link}\">here</a> to reset your password. The link expires in 1 hour.</p>" +
                    "<p>If you didn't request this, ignore this email.</p>");
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"[Reset] {ex.GetType().Name}: {ex.Message}");
            }
        }

        // Same response either way, so emails can't be enumerated
        return View("ForgotPasswordConfirmation");
    }

    [HttpGet, AllowAnonymous]
    public IActionResult ResetPassword(string email, string token) =>
        View(new ResetPasswordVM { Email = email, Token = token });

    [HttpPost, AllowAnonymous, ValidateAntiForgeryToken]
    public async Task<IActionResult> ResetPassword(ResetPasswordVM vm)
    {
        if (!ModelState.IsValid) return View(vm);

        var user = await _db.Users.FirstOrDefaultAsync(u => u.Email == vm.Email.Trim().ToLowerInvariant());
        // if (user == null || user.PasswordResetExpiry < DateTime.UtcNow ||
        // Reject reset tokens without an expiry.
        if (user == null || !user.PasswordResetExpiry.HasValue || user.PasswordResetExpiry < DateTime.UtcNow ||
            !SecurityHelper.HashMatches(vm.Token, user.PasswordResetTokenHash))
        {
            ModelState.AddModelError(string.Empty, "This reset link is invalid or has expired.");
            return View(vm);
        }

        user.PasswordHash = _hasher.HashPassword(user, vm.NewPassword);
        user.PasswordResetTokenHash = null;
        user.PasswordResetExpiry = null;
        user.FailedLoginAttempts = 0;
        user.LockoutEnd = null;          // resetting the password also unlocks the account
        await _db.SaveChangesAsync();

        TempData["Info"] = "Password updated. Please log in.";
        return RedirectToAction(nameof(Login));
    }

    // ---------------- Helpers ----------------

    // Allow at least 30 seconds between OTP emails.
    private static bool CanIssueOtp(AppUser user) =>
        user.OtpExpiry == null || user.OtpExpiry <= DateTime.UtcNow.Add(OtpLifetime).AddSeconds(-30);

    private static string IssueOtp(AppUser user)
    {
        var otp = SecurityHelper.GenerateOtp();
        user.OtpCodeHash = SecurityHelper.Hash(otp);
        user.OtpExpiry = DateTime.UtcNow.Add(OtpLifetime);
        user.FailedOtpAttempts = 0;
        return otp;
    }

    // next free ID in the team's format: A001, E001, J001
    private async Task<string> NextUserIdAsync(string prefix)
    {
        var ids = await _db.Users.Where(u => u.Id.StartsWith(prefix)).Select(u => u.Id).ToListAsync();
        return NextId(prefix, ids);
    }

    private static string NextId(string prefix, List<string> ids)
    {
        var last = ids.Select(id => id.Length > 1 && int.TryParse(id[1..], out var n) ? n : 0)
                      .DefaultIfEmpty(0).Max();
        return $"{prefix}{last + 1:D3}";
    }

    // a mail server problem shows a message instead of crashing the page
    private async Task<bool> TrySendOtpEmailAsync(AppUser user, string otp)
    {
        try
        {
            await SendOtpEmailAsync(user, otp);
            return true;
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[OTP] {ex.GetType().Name}: {ex.Message}");
            TempData["Info"] = "We couldn't send the OTP email. Please try resending it.";
            return false;
        }
    }

    private Task SendOtpEmailAsync(AppUser user, string otp) =>
        _email.SendAsync(user.Email, "Verify your email",
            $"<p>Hi {System.Net.WebUtility.HtmlEncode(user.Username)},</p>" +
            $"<p>Your verification code is <strong style=\"font-size:20px\">{otp}</strong>. It expires in {OtpLifetime.TotalMinutes:0} minutes.</p>");
}