using AutoMapper;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using UrbanApi.Data;
using UrbanApi.Dto;
using UrbanApi.Models;
using UrbanApi.Services.Interfaces;

namespace UrbanApi.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    //[Authorize]
    public class NotificationsController : ControllerBase
    {
        private readonly INotificationService _notifications;
        private readonly ILogger<NotificationsController> _logger;

        public NotificationsController(INotificationService notifications, ILogger<NotificationsController> logger)
        {
            _notifications = notifications;
            _logger = logger;
        }

        /// <summary>
        /// Create and send a notification (saves to DB and triggers senders).
        /// </summary>
        [HttpPost]
        [ProducesResponseType(typeof(NotificationDto), 201)]
        public async Task<IActionResult> Create([FromBody] NotificationCreateDto dto, CancellationToken cancellationToken)
        {
            try
            {
                var created = await _notifications.CreateAndSendAsync(dto, cancellationToken);
                return CreatedAtAction(nameof(GetForUser), new { userId = created.UserId }, created);
            }
            catch (ArgumentException aex)
            {
                _logger.LogWarning(aex, "Create notification invalid");
                return BadRequest(new { error = aex.Message });
            }
            catch (OperationCanceledException)
            {
                _logger.LogInformation("Create notification cancelled");
                return BadRequest(new { error = "Request cancelled" });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Create notification failed");
                return BadRequest(new { error = ex.Message });
            }
        }

        /// <summary>
        /// List notifications for a user (paged).
        /// </summary>
        [HttpGet("user/{userId:guid}")]
        [ProducesResponseType(typeof(List<NotificationDto>), 200)]
        public async Task<IActionResult> GetForUser([FromRoute] Guid userId, [FromQuery] int page = 1, [FromQuery] int pageSize = 50, CancellationToken cancellationToken = default)
        {
            var list = await _notifications.ListForUserAsync(userId, page, pageSize, cancellationToken);
            return Ok(list);
        }

        /// <summary>
        /// Mark notification as read.
        /// </summary>
        [HttpPost("{id:int}/read")]
        public async Task<IActionResult> MarkRead([FromRoute] int id, CancellationToken cancellationToken)
        {
            var ok = await _notifications.MarkAsReadAsync(id, cancellationToken);
            if (!ok) return NotFound();
            return Ok(new { success = true });
        }
    }
}
