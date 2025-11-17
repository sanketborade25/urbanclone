namespace UrbanApi.Services.Interfaces
{
    public interface INotificationSender
    {
        // returns true if send was accepted/successful
        Task<bool> SendAsync(Guid? userId, Guid? professionalId, string title, string message, string? metaJson = null, CancellationToken cancellationToken = default);
    }
}
