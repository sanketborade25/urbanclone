using AutoMapper;
using Microsoft.EntityFrameworkCore;
using UrbanApi.Data;
using UrbanApi.Dto;
using UrbanApi.Models;
using UrbanApi.Services.Interfaces;

namespace UrbanApi.Services.Implementations
{
    public class NotificationService : INotificationService
    {
        private readonly AppDbContext _db;
        private readonly IEnumerable<INotificationSender> _senders;
        private readonly IMapper _mapper;
        private readonly ILogger<NotificationService> _logger;
        private readonly INotificationQueue _queue;

        public NotificationService(AppDbContext db, IEnumerable<INotificationSender> senders, IMapper mapper, ILogger<NotificationService> logger, INotificationQueue notificationQueue)
        {
            _db = db ?? throw new ArgumentNullException(nameof(db));
            _senders = senders ?? Array.Empty<INotificationSender>();
            _mapper = mapper ?? throw new ArgumentNullException(nameof(mapper));
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
            _queue = notificationQueue ?? throw new ArgumentNullException(nameof(notificationQueue));
        }

        public async Task<NotificationDto> CreateAndSendAsync(NotificationCreateDto dto, CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();

            var entity = new Notification
            {
                UserId = dto.UserId,
                ProfessionalId = dto.ProfessionalId,
                Title = dto.Title,
                Message = dto.Message,
                IsRead = false,
                CreatedAt = DateTime.UtcNow,
                IsDeleted = false
            };

            _db.Notifications.Add(entity);
            await _db.SaveChangesAsync(cancellationToken);

            // Fire senders sequentially (placeholders). If you prefer parallel, use Task.WhenAll.
            //foreach (var sender in _senders)
            //{
            //    try
            //    {
            //        var ok = await sender.SendAsync(dto.UserId, dto.ProfessionalId, dto.Title, dto.Message, dto.MetaJson, cancellationToken);
            //        _logger.LogInformation("Notification sender {Sender} returned {Ok} for notification {NotificationId}", sender.GetType().Name, ok, entity.Id);
            //    }
            //    catch (Exception ex)
            //    {
            //        // Do not fail the whole request if a single sender fails — just log.
            //        _logger.LogError(ex, "Notification sender {Sender} failed for notification {NotificationId}", sender.GetType().Name, entity.Id);
            //    }
            //}

            //return _mapper.Map<NotificationDto>(entity);

            // Enqueue for background processing
            await _queue.EnqueueNotificationAsync(entity.Id, cancellationToken);

            // Return mapped DTO
            return _mapper.Map<NotificationDto>(entity);
        }

        public async Task<List<NotificationDto>> ListForUserAsync(Guid userId, int page = 1, int pageSize = 50, CancellationToken cancellationToken = default)
        {
            if (page <= 0) page = 1;
            if (pageSize <= 0 || pageSize > 200) pageSize = 50;

            var q = _db.Notifications.AsNoTracking()
                .Where(n => !n.IsDeleted && n.UserId == userId)
                .OrderByDescending(n => n.CreatedAt)
                .Skip((page - 1) * pageSize)
                .Take(pageSize);

            var list = await q.ToListAsync(cancellationToken);
            return _mapper.Map<List<NotificationDto>>(list);
        }

        public async Task<bool> MarkAsReadAsync(int notificationId, CancellationToken cancellationToken = default)
        {
            var n = await _db.Notifications.FirstOrDefaultAsync(x => x.Id == notificationId && !x.IsDeleted, cancellationToken);
            if (n == null) return false;
            n.IsRead = true;
            n.UpdatedAt = DateTime.UtcNow;
            await _db.SaveChangesAsync(cancellationToken);
            return true;
        }
    }
}
