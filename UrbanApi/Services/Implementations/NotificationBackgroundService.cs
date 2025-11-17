using Microsoft.EntityFrameworkCore;
using UrbanApi.Data;
using UrbanApi.Models;
using UrbanApi.Services.Interfaces;

namespace UrbanApi.Services.Implementations
{
    public class NotificationBackgroundService : BackgroundService
    {
        private readonly NotificationQueue _queue; // concrete queue for Reader access
        private readonly IServiceProvider _sp;
        private readonly ILogger<NotificationBackgroundService> _logger;

        // Retry config
        private const int MaxAttempts = 3;
        private static readonly TimeSpan[] Backoffs = new[]
        {
            TimeSpan.FromSeconds(2),
            TimeSpan.FromSeconds(5),
            TimeSpan.FromSeconds(10)
        };

        public NotificationBackgroundService(NotificationQueue queue, IServiceProvider sp, ILogger<NotificationBackgroundService> logger)
        {
            _queue = queue ?? throw new ArgumentNullException(nameof(queue));
            _sp = sp ?? throw new ArgumentNullException(nameof(sp));
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            _logger.LogInformation("NotificationBackgroundService started.");

            var reader = _queue.Reader;

            await foreach (var notificationId in reader.ReadAllAsync(stoppingToken))
            {
                // process each notification with retries and scoped services
                try
                {
                    await ProcessNotificationAsync(notificationId, stoppingToken);
                }
                catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
                {
                    _logger.LogInformation("Notification processing cancelled.");
                    break;
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Failed to process notification {NotificationId}", notificationId);
                }
            }

            _logger.LogInformation("NotificationBackgroundService stopped.");
        }

        private async Task ProcessNotificationAsync(int notificationId, CancellationToken cancellationToken)
        {
            // each attempt resolves new scope and senders to avoid reusing scoped DB contexts
            for (int attempt = 1; attempt <= MaxAttempts; attempt++)
            {
                cancellationToken.ThrowIfCancellationRequested();

                using var scope = _sp.CreateScope();
                var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
                var senders = scope.ServiceProvider.GetServices<INotificationSender>().ToList();
                var logger = scope.ServiceProvider.GetRequiredService<ILogger<NotificationBackgroundService>>();

                Notification? entity = null;
                try
                {
                    entity = await db.Notifications
                        .Where(n => n.Id == notificationId && !n.IsDeleted)
                        .FirstOrDefaultAsync(cancellationToken);

                    if (entity == null)
                    {
                        logger.LogWarning("Notification {NotificationId} not found or deleted; skipping.", notificationId);
                        return;
                    }

                    // Call each sender sequentially — failures are caught per sender
                    bool anySuccess = false;
                    foreach (var sender in senders)
                    {
                        try
                        {
                            var ok = await sender.SendAsync(entity.UserId, entity.ProfessionalId, entity.Title, entity.Message, null, cancellationToken);
                            if (ok)
                            {
                                anySuccess = true;
                                logger.LogInformation("Sender {Sender} succeeded for notification {NotificationId}", sender.GetType().Name, notificationId);
                            }
                            else
                            {
                                logger.LogWarning("Sender {Sender} returned false for notification {NotificationId}", sender.GetType().Name, notificationId);
                            }
                        }
                        catch (Exception ex)
                        {
                            logger.LogError(ex, "Sender {Sender} threw for notification {NotificationId}", sender.GetType().Name, notificationId);
                        }
                    }

                    // Optionally mark notification as processed (store timestamp) — we don't have a SentAt property in the model.
                    // If you want persistence, add a SentAt or DeliveryStatus column and update here.
                    if (anySuccess)
                    {
                        // update UpdatedAt to reflect it was processed
                        entity.UpdatedAt = DateTime.UtcNow;
                        await db.SaveChangesAsync(cancellationToken);
                    }

                    // done
                    return;
                }
                catch (Exception ex) when (!(ex is OperationCanceledException))
                {
                    logger.LogError(ex, "Attempt {Attempt} failed for notification {NotificationId}", attempt, notificationId);

                    if (attempt < MaxAttempts)
                    {
                        var delay = Backoffs[Math.Min(attempt - 1, Backoffs.Length - 1)];
                        logger.LogInformation("Retrying notification {NotificationId} after {Delay}s (attempt {Attempt})", notificationId, delay.TotalSeconds, attempt + 1);
                        await Task.Delay(delay, cancellationToken);
                        continue;
                    }
                    else
                    {
                        logger.LogError("Max attempts reached for notification {NotificationId}. Giving up.", notificationId);
                        // Optionally mark as failed in DB (requires model change)
                    }
                }
            }
        }
    }
}
