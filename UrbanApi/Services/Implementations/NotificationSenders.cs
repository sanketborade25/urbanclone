using UrbanApi.Services.Interfaces;

namespace UrbanApi.Services.Implementations
{
    public class NotificationSenders
    {
        // Email placeholder
        public class EmailNotificationSender : INotificationSender
        {
            private readonly ILogger<EmailNotificationSender> _logger;
            public EmailNotificationSender(ILogger<EmailNotificationSender> logger) => _logger = logger;
            public Task<bool> SendAsync(Guid? userId, Guid? professionalId, string title, string message, string? metaJson = null, CancellationToken cancellationToken = default)
            {
                // Placeholder: integrate SMTP / SendGrid / SES here
                _logger.LogInformation("EmailNotificationSender.SendAsync - toUser:{UserId} title:{Title}", userId, title);
                return Task.FromResult(true);
            }
        }
        // Webhook placeholder
        public class WebhookNotificationSender : INotificationSender
        {
            private readonly ILogger<WebhookNotificationSender> _logger;
            public WebhookNotificationSender(ILogger<WebhookNotificationSender> logger) => _logger = logger;
            public Task<bool> SendAsync(Guid? userId, Guid? professionalId, string title, string message, string? metaJson = null, CancellationToken cancellationToken = default)
            {
                // Placeholder: POST to configured URL(s)
                _logger.LogInformation("WebhookNotificationSender.SendAsync - webhook fired for user:{UserId}, title:{Title}", userId, title);
                return Task.FromResult(true);
            }
        }

        // Push placeholder
        public class PushNotificationSender : INotificationSender
        {
            private readonly ILogger<PushNotificationSender> _logger;
            public PushNotificationSender(ILogger<PushNotificationSender> logger) => _logger = logger;
            public Task<bool> SendAsync(Guid? userId, Guid? professionalId, string title, string message, string? metaJson = null, CancellationToken cancellationToken = default)
            {
                // Placeholder: integrate FCM / APNS here
                _logger.LogInformation("PushNotificationSender.SendAsync - push to user:{UserId} title:{Title}", userId, title);
                return Task.FromResult(true);
            }
        }
    }
}
