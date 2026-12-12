using System.ComponentModel.DataAnnotations;

namespace BMIT2023_As._Job_Recruitment_System.Models;

public class RegisterVM
{
    [Required]
    public string Role { get; set; } = "JobSeeker";      // "JobSeeker" or "Employer"

    [Required, MaxLength(100), Display(Name = "Full name")]
    public string Name { get; set; } = "";

    [MaxLength(100), Display(Name = "Company name")]
    public string? CompanyName { get; set; }           // employers only

    [Required, EmailAddress, MaxLength(254)]
    public string Email { get; set; } = "";

    [Phone, MaxLength(30)]
    public string? Phone { get; set; }

    [Required, StringLength(100, MinimumLength = 8), DataType(DataType.Password)]
    [RegularExpression(@"^(?=.*[a-z])(?=.*[A-Z])(?=.*\d).+$", ErrorMessage = "Use upper case, lower case and a digit.")]
    public string Password { get; set; } = "";

    [Required, DataType(DataType.Password), Compare(nameof(Password)), Display(Name = "Confirm password")]
    public string ConfirmPassword { get; set; } = "";
}

public class LoginVM
{
    [Required, Display(Name = "Email or user ID")]
    public string EmailOrUserID { get; set; } = "";

    [Required, DataType(DataType.Password)]
    public string Password { get; set; } = "";

    [Display(Name = "Remember me")]
    public bool RememberMe { get; set; }

    public string? ReturnUrl { get; set; }
}

public class VerifyOtpVM
{
    [Required, EmailAddress]
    public string Email { get; set; } = "";

    [Required, RegularExpression(@"^\d{6}$", ErrorMessage = "Enter the 6-digit code.")]
    [Display(Name = "Verification code")]
    public string Code { get; set; } = "";
}

public class ForgotPasswordVM
{
    [Required, EmailAddress]
    public string Email { get; set; } = "";
}

public class ResetPasswordVM
{
    [Required, EmailAddress]
    public string Email { get; set; } = "";

    [Required]
    public string Token { get; set; } = "";

    [Required, StringLength(100, MinimumLength = 8), DataType(DataType.Password)]
    [RegularExpression(@"^(?=.*[a-z])(?=.*[A-Z])(?=.*\d).+$", ErrorMessage = "Use upper case, lower case and a digit.")]
    [Display(Name = "New password")]
    public string NewPassword { get; set; } = "";

    [Required, DataType(DataType.Password), Compare(nameof(NewPassword)), Display(Name = "Confirm password")]
    public string ConfirmPassword { get; set; } = "";
}
