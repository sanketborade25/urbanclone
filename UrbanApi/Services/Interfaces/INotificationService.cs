using UrbanApi.Dto;

namespace UrbanApi.Services.Interfaces
{
    public interface INotificationService
    {
        Task<NotificationDto> CreateAndSendAsync(NotificationCreateDto dto, CancellationToken cancellationToken = default);
        Task<List<NotificationDto>> ListForUserAsync(Guid userId, int page = 1, int pageSize = 50, CancellationToken cancellationToken = default);
        Task<bool> MarkAsReadAsync(int notificationId, CancellationToken cancellationToken = default);
    }
}
