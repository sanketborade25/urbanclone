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
    public class BookingsController : ControllerBase
    {
        private readonly IBookingService _bookingService;
        private readonly ILogger<BookingsController> _logger;

        public BookingsController(IBookingService bookingService, ILogger<BookingsController> logger)
        {
            _bookingService = bookingService;
            _logger = logger;
        }

        /// <summary>
        /// Create a new booking (will attempt auto-assign a professional).
        /// </summary>
        [HttpPost]
        [ProducesResponseType(typeof(BookingDto), 201)]
        [ProducesResponseType(400)]
        public async Task<IActionResult> Create([FromBody] BookingCreateDto dto, CancellationToken cancellationToken)
        {
            if (!ModelState.IsValid) return BadRequest(ModelState);

            try
            {
                var booking = await _bookingService.CreateBookingAsync(dto, cancellationToken);
                return CreatedAtAction(nameof(Get), new { id = booking.Id }, booking);
            }
            catch (ArgumentException aex)
            {
                _logger.LogWarning(aex, "Invalid booking create request");
                return BadRequest(new { error = aex.Message });
            }
            catch (OperationCanceledException)
            {
                _logger.LogInformation("Create booking request was cancelled by client");
                return BadRequest(new { error = "Request cancelled" });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error while creating booking");
                return BadRequest(new { error = "Failed to create booking", details = ex.Message });
            }
        }

        /// <summary>
        /// Get booking by id
        /// </summary>
        [HttpGet("{id:guid}")]
        [ProducesResponseType(typeof(BookingDto), 200)]
        [ProducesResponseType(404)]
        public async Task<IActionResult> Get([FromRoute] Guid id, CancellationToken cancellationToken)
        {
            var booking = await _bookingService.GetBookingAsync(id, cancellationToken);
            if (booking == null) return NotFound();
            return Ok(booking);
        }

        /// <summary>
        /// List bookings (paged)
        /// </summary>
        [HttpGet]
        [ProducesResponseType(typeof(List<BookingDto>), 200)]
        public async Task<IActionResult> List([FromQuery] int page = 1, [FromQuery] int pageSize = 20, CancellationToken cancellationToken = default)
        {
            var bookings = await _bookingService.ListBookingsAsync(page, pageSize, cancellationToken);
            return Ok(bookings);
        }

        /// <summary>
        /// Assign a professional to a booking (professional accepts in UI or via endpoint).
        /// </summary>
        [HttpPost("{id:guid}/assign")]
        [ProducesResponseType(200)]
        [ProducesResponseType(400)]
        [ProducesResponseType(404)]
        public async Task<IActionResult> AssignProfessional([FromRoute] Guid id, [FromBody] AssignProfessionalDto dto, CancellationToken cancellationToken)
        {
            if (!ModelState.IsValid) return BadRequest(ModelState);

            try
            {
                var ok = await _bookingService.AssignProfessionalAsync(id, dto, cancellationToken);
                if (!ok) return BadRequest(new { error = "Unable to assign professional (not found / unavailable / conflict)" });
                return Ok(new { success = true });
            }
            catch (OperationCanceledException)
            {
                _logger.LogInformation("AssignProfessional request was cancelled by client");
                return BadRequest(new { error = "Request cancelled" });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "AssignProfessional failed");
                return BadRequest(new { error = ex.Message });
            }
        }

        /// <summary>
        /// Update booking status (e.g., Accepted, InProgress, Completed, Cancelled).
        /// </summary>
        [HttpPost("{id:guid}/status")]
        [ProducesResponseType(200)]
        [ProducesResponseType(400)]
        [ProducesResponseType(404)]
        public async Task<IActionResult> UpdateStatus([FromRoute] Guid id, [FromBody] UpdateStatusDto dto, CancellationToken cancellationToken)
        {
            if (!ModelState.IsValid) return BadRequest(ModelState);

            try
            {
                var ok = await _bookingService.UpdateStatusAsync(id, dto, cancellationToken);
                if (!ok) return NotFound();
                return Ok(new { success = true });
            }
            catch (InvalidOperationException iox)
            {
                _logger.LogWarning(iox, "Invalid status transition");
                return BadRequest(new { error = iox.Message });
            }
            catch (OperationCanceledException)
            {
                _logger.LogInformation("UpdateStatus request was cancelled by client");
                return BadRequest(new { error = "Request cancelled" });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "UpdateStatus failed");
                return BadRequest(new { error = ex.Message });
            }
        }

        /// <summary>
        /// Find matching professionals for a booking (useful for admin / UI suggestions).
        /// </summary>
        [HttpGet("{id:guid}/professionals")]
        [ProducesResponseType(typeof(List<ProfessionalDto>), 200)]
        [ProducesResponseType(404)]
        public async Task<IActionResult> FindProfessionals([FromRoute] Guid id, [FromQuery] int max = 10, CancellationToken cancellationToken = default)
        {
            var list = await _bookingService.FindMatchingProfessionalsAsync(id, max, cancellationToken);
            return Ok(list);
        }

        /// <summary>
        /// Create a payment stub for a booking (mark booking Paid if status "Paid").
        /// </summary>
        [HttpPost("payments")]
        [ProducesResponseType(typeof(PaymentDto), 201)]
        [ProducesResponseType(400)]
        public async Task<IActionResult> CreatePayment([FromBody] PaymentCreateDto dto, CancellationToken cancellationToken)
        {
            if (!ModelState.IsValid) return BadRequest(ModelState);

            try
            {
                var payment = await _bookingService.CreatePaymentStubAsync(dto, cancellationToken);
                return CreatedAtAction(nameof(Get), new { id = dto.BookingId }, payment);
            }
            catch (ArgumentException aex)
            {
                _logger.LogWarning(aex, "Invalid payment create request");
                return BadRequest(new { error = aex.Message });
            }
            catch (OperationCanceledException)
            {
                _logger.LogInformation("CreatePayment request was cancelled by client");
                return BadRequest(new { error = "Request cancelled" });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Payment creation failed");
                return BadRequest(new { error = ex.Message });
            }
        }
    }
}
