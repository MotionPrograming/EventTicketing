namespace EventTicketing.Api.Services;

public class ReservationExpiryWorker(IServiceScopeFactory scopeFactory, ILogger<ReservationExpiryWorker> logger)
    : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromSeconds(30));
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                using var scope = scopeFactory.CreateScope();
                var service = scope.ServiceProvider.GetRequiredService<BookingService>();
                var count = await service.ExpirePendingAsync();
                if (count > 0) logger.LogInformation("Expired {Count} reservations", count);
            }
            catch (Exception ex) { logger.LogError(ex, "Reservation expiry cycle failed"); }
            await timer.WaitForNextTickAsync(stoppingToken);
        }
    }
}
