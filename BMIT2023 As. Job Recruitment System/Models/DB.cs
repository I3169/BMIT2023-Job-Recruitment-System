using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace BMIT2023_As._Job_Recruitment_System.Models;

#nullable disable warnings

public class DB(DbContextOptions options) : DbContext(options)
{
    // DB Sets
    public DbSet<User> Users { get; set; }
    public DbSet<JobSeeker> JobSeekers { get; set; }
    public DbSet<Company> Companies { get; set; }
    public DbSet<Address> Addresses { get; set; }
    public DbSet<BranchContact> BranchContacts { get; set; }
    public DbSet<Education> Educations { get; set; }
    public DbSet<Employment> Employments { get; set; }
    public DbSet<Industry> Industries { get; set; }
    public DbSet<Tag> Tags { get; set; }
    public DbSet<Job> Jobs { get; set; }
    public DbSet<SavedJob> SavedJobs { get; set; }
    public DbSet<RecentlyViewedJob> RecentlyViewedJobs { get; set; }
    public DbSet<SubscriptionPlan> SubscriptionPlans { get; set; }
    public DbSet<Subscription> Subscriptions { get; set; }
    public DbSet<Payment> Payments { get; set; }
    public DbSet<JobApplication> JobApplications { get; set; }
    public DbSet<ApplicationDocument> ApplicationDocuments { get; set; }
    public DbSet<InterviewSlot> InterviewSlots { get; set; }
    public DbSet<Interview> Interviews { get; set; }

    // CHANGE 6 (only if "multiple cascade paths" error): no cascade delete
    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);
        foreach (var fk in builder.Model.GetEntityTypes().SelectMany(e => e.GetForeignKeys()))
        {
            fk.DeleteBehavior = DeleteBehavior.NoAction;
        }
    }
}

// Entity Classes -------------------------------------------------------------

// User Info

public class User
{
    [Key, MaxLength(10)]
    public string Id { get; set; }
    [MaxLength(100)]
    public string Username { get; set; }
    [MaxLength(100)]
    public string Email { get; set; }
    [MaxLength(100)]
    public string PasswordHash { get; set; }
    [MaxLength(100)]
    public string DisplayName { get; set; }
    [MaxLength(20)]
    public string Phone { get; set; }
    [MaxLength(20)]
    public string AccountStatus { get; set; }
    public DateTime CreatedAt { get; set; }
    [MaxLength(100)]
    public string? ProfilePhoto { get; set; }

    public string Role => GetType().Name;

    // Nav
    public List<Tag> Tags { get; set; } = [];
}

public class JobSeeker : User
{
    public DateTime? DateOfBirth { get; set; }
    [MaxLength(10)]
    public string? Gender { get; set; }
    [MaxLength(100)]
    public string? Location { get; set; }
    [Precision(10, 2)]
    public decimal? PreferredSalary { get; set; }
    [MaxLength(10)]
    public string? AddressId { get; set; }

    // Nav
    public Address? Address { get; set; }
    public List<Education> Educations { get; set; } = [];
    public List<Employment> Employments { get; set; } = [];
    public List<JobApplication> JobApplications { get; set; } = [];
}

public class Company : User
{
    [MaxLength(500)]
    public string? Description { get; set; }
    [MaxLength(100)]
    public string? Website { get; set; }
    [MaxLength(10)]
    public string? IndustryId { get; set; }

    // Nav
    public Industry? Industry { get; set; }
    public List<Address> Addresses { get; set; } = [];
    public List<BranchContact> BranchContacts { get; set; } = [];
    public List<Job> Jobs { get; set; } = [];
    public List<Subscription> Subscriptions { get; set; } = [];
}

public class Address
{
    [Key, MaxLength(10)]
    public string Id { get; set; }
    [MaxLength(50)]
    public string Country { get; set; }
    [MaxLength(100)]
    public string Address1 { get; set; }
    [MaxLength(100)]
    public string? Address2 { get; set; }
    [MaxLength(100)]
    public string? Address3 { get; set; }
    [MaxLength(50)]
    public string Locality { get; set; }
    [MaxLength(50)]
    public string FirstLevelDivision { get; set; }
    [MaxLength(10)]
    public string PostalCode { get; set; }
    [MaxLength(10)]
    public string? CompanyId { get; set; }

    // Nav
    public Company? Company { get; set; }
}

// 1 company account, many branches (each branch = 1 address)
[PrimaryKey(nameof(CompanyId), nameof(AddressId))]
public class BranchContact
{
    [MaxLength(10)]
    public string CompanyId { get; set; }
    [MaxLength(10)]
    public string AddressId { get; set; }
    [MaxLength(100)]
    public string Name { get; set; }
    [MaxLength(100)]
    public string Email { get; set; }
    [MaxLength(20)]
    public string Phone { get; set; }

    // Nav
    public Company Company { get; set; }
    public Address Address { get; set; }
}

public class Education
{
    [Key, MaxLength(10)]
    public string Id { get; set; }
    [MaxLength(10)]
    public string JobSeekerId { get; set; }
    [MaxLength(100)]
    public string Institution { get; set; }
    [MaxLength(100)]
    public string Qualification { get; set; }
    [MaxLength(100)]
    public string FieldOfStudy { get; set; }
    public DateTime StartDate { get; set; }
    public DateTime? EndDate { get; set; }

    // Nav
    public JobSeeker JobSeeker { get; set; }
}

public class Employment
{
    [Key, MaxLength(10)]
    public string Id { get; set; }
    [MaxLength(10)]
    public string JobSeekerId { get; set; }
    [MaxLength(100)]
    public string CompanyName { get; set; }
    [MaxLength(100)]
    public string Position { get; set; }
    [MaxLength(500)]
    public string? Description { get; set; }
    public DateTime StartDate { get; set; }
    public DateTime? EndDate { get; set; }

    // Nav
    public JobSeeker JobSeeker { get; set; }
}

// Labeling

public class Industry
{
    [Key, MaxLength(10)]
    public string Id { get; set; }
    [MaxLength(100)]
    public string Name { get; set; }
    [MaxLength(500)]
    public string? Description { get; set; }

    // Nav
    public List<Company> Companies { get; set; } = [];
}

public class Tag
{
    [Key, MaxLength(10)]
    public string Id { get; set; }
    [MaxLength(50)]
    public string Name { get; set; }
    [MaxLength(200)]
    public string? Description { get; set; }
    [MaxLength(10)]
    public string? CompanyId { get; set; }          // CHANGE 2: optional (was int)

    // Nav
    public Company? Company { get; set; }        // CHANGE 2: nullable
    public List<User> Users { get; set; } = [];
    public List<Job> Jobs { get; set; } = [];
}

// Jobs

public class Job
{
    [Key, MaxLength(10)]
    public string Id { get; set; }
    [MaxLength(100)]
    public string Title { get; set; }
    [MaxLength(2000)]
    public string Description { get; set; }
    [MaxLength(2000)]
    public string Requirements { get; set; }
    [Precision(10, 2)]
    public decimal SalaryMin { get; set; }
    [Precision(10, 2)]
    public decimal SalaryMax { get; set; }
    [MaxLength(20)]
    public string Status { get; set; }
    public DateTime PostedDate { get; set; }
    public DateTime ExpiryDate { get; set; }
    public int ViewCount { get; set; }
    public int Vacancies { get; set; }
    [MaxLength(100)]
    public string Location { get; set; }
    [MaxLength(20)]
    public string JobType { get; set; }          // CHANGE 1: new
    public double? Latitude { get; set; }        // CHANGE 1: double?
    public double? Longitude { get; set; }       // CHANGE 1: double?
    [MaxLength(10)]
    public string CompanyId { get; set; }

    // Nav
    public Company Company { get; set; }
    public List<Tag> Tags { get; set; } = [];
    public List<JobApplication> JobApplications { get; set; } = [];
}

[PrimaryKey(nameof(UserId), nameof(JobId))]
public class SavedJob
{
    [MaxLength(10)]
    public string UserId { get; set; }
    [MaxLength(10)]
    public string JobId { get; set; }
    public DateTime SavedDate { get; set; }

    // Nav (CHANGE 3)
    public User User { get; set; }
    public Job Job { get; set; }
}

[PrimaryKey(nameof(UserId), nameof(JobId))]
public class RecentlyViewedJob
{
    [MaxLength(10)]
    public string UserId { get; set; }
    [MaxLength(10)]
    public string JobId { get; set; }
    public DateTime ViewedDateTime { get; set; }
}

// Subscription

public class SubscriptionPlan
{
    [Key, MaxLength(10)]
    public string Id { get; set; }
    [MaxLength(100)]
    public string Name { get; set; }
    [Precision(10, 2)]
    public decimal Price { get; set; }
    public int Duration { get; set; }
    public int JobPostingLimit { get; set; }
    public bool IsPremium { get; set; }
    [MaxLength(500)]
    public string? Description { get; set; }
    [MaxLength(20)]
    public string Status { get; set; }

    // Nav
    public List<Subscription> Subscriptions { get; set; } = [];
}

public class Subscription
{
    [Key, MaxLength(10)]
    public string Id { get; set; }
    public DateTime StartDate { get; set; }
    public DateTime EndDate { get; set; }
    [MaxLength(20)]
    public string Status { get; set; }
    public DateTime CreatedAt { get; set; }
    [MaxLength(10)]
    public string CompanyId { get; set; }
    [MaxLength(10)]
    public string PlanId { get; set; }

    // Nav
    public Company Company { get; set; }
    public SubscriptionPlan SubscriptionPlan { get; set; }
    public List<Payment> Payments { get; set; } = [];
}

public class Payment
{
    [Key, MaxLength(10)]
    public string Id { get; set; }
    [Precision(10, 2)]
    public decimal Amount { get; set; }
    [MaxLength(50)]
    public string PaymentMethod { get; set; }
    public DateTime PaymentDate { get; set; }
    [MaxLength(20)]
    public string PaymentStatus { get; set; }
    [MaxLength(100)]
    public string TransactionId { get; set; }
    public DateTime? PaidAt { get; set; }
    [MaxLength(10)]
    public string SubscriptionId { get; set; }

    // Nav
    public Subscription Subscription { get; set; }
}

// Application

public class JobApplication
{
    [Key, MaxLength(10)]
    public string Id { get; set; }
    public DateTime Date { get; set; }
    [MaxLength(20)]
    public string Status { get; set; }
    [MaxLength(500)]
    public string? Remarks { get; set; }
    [MaxLength(10)]
    public string UserId { get; set; }
    [MaxLength(10)]
    public string JobId { get; set; }

    // Nav
    public JobSeeker User { get; set; }
    public Job Job { get; set; }
    public List<ApplicationDocument> ApplicationDocuments { get; set; } = [];   // CHANGE 4
}

public class ApplicationDocument
{
    [Key, MaxLength(10)]
    public string DocumentId { get; set; }
    [MaxLength(100)]
    public string DocumentName { get; set; }
    [MaxLength(20)]
    public string DocumentType { get; set; }
    [MaxLength(200)]
    public string FilePath { get; set; }
    public DateTime UploadedDate { get; set; }
    [MaxLength(10)]
    public string ApplicationId { get; set; }

    // Nav (CHANGE 5)
    [ForeignKey(nameof(ApplicationId))]
    public JobApplication JobApplication { get; set; }
}

// Interview

public class InterviewSlot
{
    [Key, MaxLength(10)]
    public string SlotId { get; set; }
    [MaxLength(10)]
    public string CompanyId { get; set; }
    public DateTime StartDateTime { get; set; }
    public DateTime EndDateTime { get; set; }
    [MaxLength(20)]
    public string InterviewType { get; set; }
    [MaxLength(100)]
    public string? Location { get; set; }
    [MaxLength(200)]
    public string? MeetingLink { get; set; }
    [MaxLength(20)]
    public string Status { get; set; }
}

public class Interview
{
    [Key, MaxLength(10)]
    public string InterviewId { get; set; }
    [MaxLength(10)]
    public string ApplicationId { get; set; }
    [MaxLength(10)]
    public string SlotId { get; set; }
    [MaxLength(20)]
    public string Status { get; set; }
    public DateTime BookedAt { get; set; }
}
