using Microsoft.EntityFrameworkCore;

namespace BMIT2023_As._Job_Recruitment_System.Models;

public class DB(DbContextOptions options) : DbContext(options)
{
    public DbSet<User> Users { get; set; }

    public DbSet<Company> Companies { get; set; }

    public DbSet<Announcement> Announcements { get; set; }

    public DbSet<AnnouncementRead> AnnouncementReads { get; set; }

    public DbSet<SubscriptionPlan> SubscriptionPlans { get; set; }

    public DbSet<PaymentTransaction> PaymentTransactions { get; set; }

    public DbSet<Subscription> Subscriptions { get; set; }
}