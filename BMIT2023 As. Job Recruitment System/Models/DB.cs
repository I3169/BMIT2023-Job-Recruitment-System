using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace BMIT2023_As._Job_Recruitment_System.Models;

#nullable disable warnings

public class DB(DbContextOptions options) : DbContext(options)
{
    public DbSet<User> Users { get; set; }
    public DbSet<JobSeeker> JobSeekers { get; set; }
    public DbSet<Company> Companies { get; set; }
    public DbSet<BranchContact> BranchContacts { get; set; }
    public DbSet<Address> Addresses { get; set; }
    public DbSet<Education> Educations { get; set; }
    public DbSet<Employment> Employments { get; set; }
    public DbSet<Industry> Industries { get; set; }
    public DbSet<Category> Categories { get; set; }
    public DbSet<Tag> Tags { get; set; }
    public DbSet<Job> Jobs { get; set; }
    public DbSet<SavedJob> SavedJobs { get; set; }

    public DbSet<Admin> Admins { get; set; }
    public DbSet<Announcement> Announcements { get; set; }
    public DbSet<AnnouncementRead> AnnouncementRead { get; set; }
    public DbSet<SubscriptionPlan> SubscriptionPlans { get; set; }
    public DbSet<PaymentTransaction> PaymentTransactions { get; set; }
    public DbSet<Subscription> Subscriptions { get; set; }
    public DbSet<JobApplication> JobApplications { get; set; }
    public DbSet<ApplicationDocument> ApplicationDocuments { get; set; }
    public DbSet<InterviewSlot> InterviewSlots { get; set; }
    public DbSet<Interview> Interviews { get; set; }
}

[Index(nameof(Email), IsUnique = true)]
public class User
{
    [Key, MaxLength(20)]
    public string Id { get; set; }

    [Required, MaxLength(100)]
    public string Username { get; set; }
    [Required, EmailAddress, MaxLength(254)]
    public string Email { get; set; }
    public string PasswordHash { get; set; }
    public string? Phone { get; set; }
    public string? AccountStatus { get; set; }
    public DateTime CreatedAt { get; set; }
    public string? ProfilePhoto { get; set; }
    public string Role => this is Company ? "Employer" : GetType().Name;
    public bool IsBlocked { get; set; }

    // Email verification (OTP)
    public bool EmailVerified { get; set; }
    public string? OtpCodeHash { get; set; }
    public DateTime? OtpExpiry { get; set; }
    public int FailedOtpAttempts { get; set; }

    // Login blocking
    public int FailedLoginAttempts { get; set; }
    public DateTime? LockoutEnd { get; set; }

    // Password reset
    public string? PasswordResetTokenHash { get; set; }
    public DateTime? PasswordResetExpiry { get; set; }

    public List<AnnouncementRead> AnnouncementRead { get; set; } = [];
}

public class Admin : User
{
}
public class JobSeeker : User
{
    public string? FirstName { get; set; }
    public string? LastName { get; set; }
    public DateTime? DateOfBirth { get; set; }
    public string? Gender { get; set; }
    public string? Location { get; set; }
    [Precision(10, 2)]
    public decimal? PreferredSalary { get; set; }
    public string? ResumeFile { get; set; }
    public string? AddressId { get; set; }

    public Address? Address { get; set; }
    public List<Education> Education { get; set; } = [];
    public List<Employment> Experience { get; set; } = [];
    public List<Tag> Tag { get; set; } = [];
}

public class Company : User
{
    [Required, MaxLength(100)]
    public string CompanyName { get; set; }
    public string? Description { get; set; }
    public string? Website { get; set; }
    public string? IndustryId { get; set; }

    public Industry? Industry { get; set; }
    public List<Address> Address { get; set; } = [];
    public List<BranchContact> BranchContact { get; set; } = [];
    public List<PaymentTransaction> PaymentTransaction { get; set; } = [];
}

[PrimaryKey("CompanyId", "AddressId")]
public class BranchContact
{
    public string CompanyId { get; set; }
    public string AddressId { get; set; }
    public string Email { get; set; }
    public string Phone { get; set; }

    public Company Company { get; set; }

    [DeleteBehavior(DeleteBehavior.NoAction)]
    public Address Address { get; set; }
}

public class Address
{
    [Key, MaxLength(50)]
    public string Id { get; set; }
    public string Country { get; set; }
    public string Address1 { get; set; }
    public string City { get; set; }
    public string Locality { get; set; }
    public string FirstLevelDivision { get; set; }
    public string PostalCode { get; set; }

    // Optional direct company-address association retained from teammate design.
    public string? CompanyId { get; set; }
    public Company? Company { get; set; }
}

public class Education
{
    [Key, MaxLength(50)]
    public string Id { get; set; }
    public string Institution { get; set; }
    public string Qualification { get; set; }
    public string FieldOfStudy { get; set; }
    public DateTime StartDate { get; set; }
    public DateTime EndDate { get; set; }
    public string JobSeekerId { get; set; }
    public JobSeeker JobSeeker { get; set; }
}

public class Employment
{
    [Key, MaxLength(50)]
    public string Id { get; set; }
    public string CompanyName { get; set; }
    public string Position { get; set; }
    public string Description { get; set; }
    public DateTime StartDate { get; set; }
    public DateTime? EndDate { get; set; }

    public string JobSeekerId { get; set; }
    public JobSeeker JobSeeker { get; set; }
}

public class Industry
{
    [Key, MaxLength(50)]
    public string Id { get; set; }
    public string Name { get; set; }
    public string Description { get; set; }

    public List<Company> Company { get; set; } = [];
    public List<Category> Category { get; set; } = [];
}

public class Category
{
    [Key, MaxLength(50)]
    public string Id { get; set; }
    [Required, MaxLength(100)]
    public string Name { get; set; }
    public string IndustryId { get; set; }

    public Industry Industry { get; set; }
    public List<Job> Job { get; set; } = [];
}

public class Tag
{
    [Key, MaxLength(50)]
    public string Id { get; set; }
    public string Name { get; set; }
    public string Description { get; set; }

    public List<Job> Job { get; set; } = [];
    public List<JobSeeker> JobSeeker { get; set; } = [];
}

public class Job
{
    [Key, MaxLength(50)]
    public string Id { get; set; }
    public string Title { get; set; }
    public string Description { get; set; }
    public string Requirements { get; set; }
    [Precision(10, 2)]
    public decimal SalaryMin { get; set; }
    [Precision(10, 2)]
    public decimal SalaryMax { get; set; }
    public string Status { get; set; }
    public DateTime PostedDate { get; set; }
    public DateTime ExpiryDate { get; set; }
    public int ViewCount { get; set; }
    public int Vacancies { get; set; }
    public string Location { get; set; }
    public string JobType { get; set; }
    public double? Latitude { get; set; }
    public double? Longitude { get; set; }
    public string CompanyId { get; set; }
    public string? CategoryId { get; set; }

    public Category? Category { get; set; }
    [DeleteBehavior(DeleteBehavior.NoAction)]
    public Company Company { get; set; }
    public List<Tag> Tag { get; set; } = [];
    public List<JobApplication> JobApplication { get; set; } = [];
}

[PrimaryKey("UserId", "JobId")]
public class SavedJob
{
    [ForeignKey(nameof(JobSeeker))]
    public string UserId { get; set; }
    public string JobId { get; set; }
    public DateTime SavedDate { get; set; }

    public JobSeeker JobSeeker { get; set; }
    public Job Job { get; set; }
}

public class Announcement
{
    [Key, MaxLength(20)]
    public string Id { get; set; } = "";
    [Required, MaxLength(150)]
    public string Title { get; set; } = "";
    [Required, MaxLength(4000)]
    public string Content { get; set; } = "";
    public DateTime CreatedAt { get; set; }
    public bool IsDeleted { get; set; }

    public List<AnnouncementRead> AnnouncementRead { get; set; } = [];
}

[PrimaryKey(nameof(UserID), nameof(AnnouncementID))]
public class AnnouncementRead
{
    public string UserID { get; set; } = "";
    public string AnnouncementID { get; set; } = "";
    public DateTime ReadAtUtc { get; set; } = DateTime.UtcNow;

    public User User { get; set; } = null!;
    public Announcement Announcement { get; set; } = null!;
}

public class SubscriptionPlan
{
    [Key, MaxLength(7)]
    public string Id { get; set; } = "";
    [Required, MaxLength(100)]
    public string Name { get; set; } = "";
    [Precision(10, 2)]
    public decimal Price { get; set; }
    public int DurationMonths { get; set; }
    public int JobPostingLimit { get; set; }

    public List<PaymentTransaction> PaymentTransaction { get; set; } = [];
}

[Index(nameof(StripeSessionID), IsUnique = true)]
public class PaymentTransaction
{
    [Key]
    public Guid PaymentID { get; set; } = Guid.NewGuid();
    [Precision(10, 2)]
    public decimal Amount { get; set; }
    [MaxLength(10)]
    public string Status { get; set; } = "Pending";
    [MaxLength(255)]
    public string? StripeSessionID { get; set; }
    [MaxLength(255)]
    public string? StripePaymentIntentID { get; set; }
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime? PaidAtUtc { get; set; }
    public DateTime? FulfilledAtUtc { get; set; }
    public DateTime? ReceiptEmailSentAtUtc { get; set; }

    public string CompanyID { get; set; } = "";
    public string PlanID { get; set; } = "";
    public Company Company { get; set; } = null!;
    public SubscriptionPlan Plan { get; set; } = null!;
    public Subscription? Subscription { get; set; }
}

public class Subscription
{
    [Key, MaxLength(36)]
    public string Id { get; set; } = "";
    public DateTime StartAtUtc { get; set; }
    public DateTime EndAtUtc { get; set; }
    public DateTime? ExpiryReminderSentAtUtc { get; set; }
    public DateTime? ExpiryNoticeSentAtUtc { get; set; }
    public Guid PaymentID { get; set; }

    public PaymentTransaction Payment { get; set; } = null!;
}

[Index(nameof(UserId), nameof(JobId), IsUnique = true)]
public class JobApplication
{
    [Key, MaxLength(50)]
    public string Id { get; set; }
    public DateTime Date { get; set; }
    public string Status { get; set; }
    public int YearsOfExperience { get; set; }
    public string HighestEducation { get; set; }
    [Precision(10, 2)]
    public decimal ExpectedSalary { get; set; }
    public string Remarks { get; set; }
    [ForeignKey("JobSeeker")]
    public string UserId { get; set; }
    public string JobId { get; set; }

    public JobSeeker JobSeeker { get; set; }

    public Job Job { get; set; }
}

public class ApplicationDocument
{
    [Key, MaxLength(50)]
    public string Id { get; set; }
    public string DocumentName { get; set; }
    public string DocumentType { get; set; }
    public string FilePath { get; set; }
    public DateTime UploadedDate { get; set; }
    [ForeignKey(nameof(JobApplication))]
    public string ApplicationId { get; set; }
    public JobApplication JobApplication { get; set; }
}

public class InterviewSlot
{
    [Key, MaxLength(50)]
    public string SlotId { get; set; }
    public DateTime StartDateTime { get; set; }
    public DateTime EndDateTime { get; set; }
    public string InterviewType { get; set; }
    public string? Location { get; set; }
    public string? MeetingLink { get; set; }
    public string Status { get; set; }
    public string CompanyId { get; set; }
    public Company Company { get; set; }
}

public class Interview
{
    [Key, MaxLength(50)]
    public string InterviewId { get; set; }
    public string Status { get; set; }
    public DateTime BookedAt { get; set; }
    public bool ReminderSent { get; set; }
    [ForeignKey(nameof(JobApplication))]
    public string ApplicationId { get; set; }
    public string SlotId { get; set; }

    public JobApplication JobApplication { get; set; }
    // User -> JobApplication -> Interview and User -> InterviewSlot -> Interview.

    [DeleteBehavior(DeleteBehavior.NoAction)]
    public InterviewSlot Slot { get; set; }
}
