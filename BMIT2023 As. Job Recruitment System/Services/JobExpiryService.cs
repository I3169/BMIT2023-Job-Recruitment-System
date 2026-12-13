using BMIT2023_As._Job_Recruitment_System.Models;
using Microsoft.EntityFrameworkCore;

namespace BMIT2023_As._Job_Recruitment_System.Services
{
    public class JobExpiryService : BackgroundService
    {
        private readonly IServiceScopeFactory scopeFactory;
        private readonly ILogger<JobExpiryService> logger;

        private static readonly TimeSpan CheckEvery = TimeSpan.FromHours(1);

        public JobExpiryService(IServiceScopeFactory scopeFactory, ILogger<JobExpiryService> logger)
        {
            this.scopeFactory = scopeFactory;
            this.logger = logger;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            while (!stoppingToken.IsCancellationRequested)
            {
                try
                {
                    using var scope = scopeFactory.CreateScope();
                    var db = scope.ServiceProvider.GetRequiredService<DB>();

                    // .Where(j => j.Status == "Published" && j.ExpiryDate <= DateTime.Now)
                    // Expire active jobs, including legacy published records.
                    int expired = await db.Jobs.PublishedJobs()
                        .Where(j => j.ExpiryDate <= DateTime.Now)
                        .ExecuteUpdateAsync(s => s.SetProperty(j => j.Status, "Expired"));

                    if (expired > 0)
                        logger.LogInformation("Expired {Count} job posting(s)", expired);
                }
                catch (Exception ex)
                {
                    logger.LogError(ex, "Job expiry check failed");
                }

                await Task.Delay(CheckEvery, stoppingToken);
            }
        }
    }
}