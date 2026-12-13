using Microsoft.EntityFrameworkCore;

namespace BMIT2023_As._Job_Recruitment_System.Services;

public class PaymentVerificationService(IServiceScopeFactory scopeFactory,
    IConfiguration cf, ILogger<PaymentVerificationService> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            await Task.Delay(TimeSpan.FromMinutes(1), stoppingToken);
            var key = cf["Stripe:SecretKey"];
            if (key == null || !key.StartsWith("sk_test_", StringComparison.Ordinal))
                continue;

            try
            {
                using var scope = scopeFactory.CreateScope();
                var db = scope.ServiceProvider.GetRequiredService<DB>();
                var ids = await db.PaymentTransactions.AsNoTracking()
                    .Where(p => p.Status == "Pending" && p.StripeSessionID != null)
                    .OrderBy(p => p.CreatedAtUtc).Select(p => p.PaymentID)
                    .ToListAsync(stoppingToken);
                foreach (var id in ids)
                {
                    stoppingToken.ThrowIfCancellationRequested();
                    using var paymentScope = scopeFactory.CreateScope();
                    var service = paymentScope.ServiceProvider.GetRequiredService<PaymentService>();
                    await service.VerifyAsync(id);
                }
            }
            catch (Exception ex) when (!stoppingToken.IsCancellationRequested)
            {
                logger.LogWarning(ex, "Payment verification check failed.");
            }
        }
    }
}
