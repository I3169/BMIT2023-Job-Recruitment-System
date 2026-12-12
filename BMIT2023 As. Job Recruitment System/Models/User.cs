using System.ComponentModel.DataAnnotations;

namespace BMIT2023_As._Job_Recruitment_System.Models;
public class User
{
    //test only
    [Key, MaxLength(20)]
    public string UserID { get; set; } = "";

    [Required, MaxLength(100)]
    public string Name { get; set; } = "";

    [Required, EmailAddress, MaxLength(254)]
    public string Email { get; set; } = "";

    [MaxLength(100)]
    public string? CompanyName { get; set; }

    [Required, MaxLength(20)]
    public string Role { get; set; } = "Member";

    //admin block acc
    public bool IsBlocked { get; set; }

    //latest announcement 
    public DateTime? LastSeenAnnouncementAt { get; set; }

    // ----- Module 1: Security & Authentication -----
    [Phone, MaxLength(30)]
    public string? Phone { get; set; }

    // empty for sample users, so they cannot log in until a password is set
    public string PasswordHash { get; set; } = "";

    // email verification (OTP)
    public bool EmailVerified { get; set; }
    public string? OtpCodeHash { get; set; }
    public DateTime? OtpExpiry { get; set; }
    public int FailedOtpAttempts { get; set; }

    // login blocking
    public int FailedLoginAttempts { get; set; }
    public DateTime? LockoutEnd { get; set; }

    // password reset
    public string? PasswordResetTokenHash { get; set; }
    public DateTime? PasswordResetExpiry { get; set; }
}
