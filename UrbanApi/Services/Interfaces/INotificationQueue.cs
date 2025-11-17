namespace UrbanApi.Services.Interfaces
{
    //// Enqueue notification id for background processing
    public interface INotificationQueue
    {
        ValueTask EnqueueNotificationAsync(int notificationId, CancellationToken cancellationToken = default);
    }
}
