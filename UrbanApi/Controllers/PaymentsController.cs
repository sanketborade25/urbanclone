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
    public class PaymentsController : ControllerBase
    {
        private readonly IPaymentService _payments;
        private readonly ILogger<PaymentsController> _logger;

        public PaymentsController(IPaymentService payments, ILogger<PaymentsController> logger)
        {
            _payments = payments;
            _logger = logger;
        }

        [HttpPost("create")]
        [ProducesResponseType(typeof(PaymentDto), 201)]
        [ProducesResponseType(400)]
        public async Task<IActionResult> Create([FromBody] PaymentCreateDto dto, CancellationToken cancellationToken)
        {
            try
            {
                var created = await _payments.CreatePaymentAsync(dto, cancellationToken);
                return CreatedAtAction(nameof(GetById), new { id = created.Id }, created);
            }
            catch (ArgumentException aex)
            {
                _logger.LogWarning(aex, "Payment create invalid");
                return BadRequest(new { error = aex.Message });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Payment create failed");
                return BadRequest(new { error = ex.Message });
            }
        }

        [HttpGet("{id:int}")]
        [ProducesResponseType(typeof(PaymentDto), 200)]
        public async Task<IActionResult> GetById([FromRoute] int id, CancellationToken cancellationToken)
        {
            var p = await _payments.GetByIdAsync(id, cancellationToken);
            if (p == null) return NotFound();
            return Ok(p);
        }

        [HttpGet("booking/{bookingId:guid}")]
        [ProducesResponseType(typeof(PaymentDto), 200)]
        public async Task<IActionResult> GetByBooking([FromRoute] Guid bookingId, CancellationToken cancellationToken)
        {
            var p = await _payments.GetByBookingIdAsync(bookingId, cancellationToken);
            if (p == null) return NotFound();
            return Ok(p);
        }

        [HttpPost("{id:int}/status")]
        public async Task<IActionResult> UpdateStatus([FromRoute] int id, [FromBody] PaymentStatusUpdateDto dto, CancellationToken cancellationToken)
        {
            try
            {
                var ok = await _payments.UpdateStatusAsync(id, dto, cancellationToken);
                if (!ok) return NotFound();
                return Ok(new { success = true });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Update payment status failed");
                return BadRequest(new { error = ex.Message });
            }
        }

        [HttpPost("{id:int}/refund")]
        public async Task<IActionResult> Refund([FromRoute] int id, [FromBody] RefundRequestDto dto, CancellationToken cancellationToken)
        {
            try
            {
                var res = await _payments.RefundAsync(id, dto, cancellationToken);
                if (!res.Success) return BadRequest(new { error = res.Error });
                return Ok(res);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Refund failed");
                return BadRequest(new { error = ex.Message });
            }
        }

        // Optional: verify webhook or provider callback endpoint for real gateway
        [HttpPost("webhook/{provider}")]
        public async Task<IActionResult> ProviderWebhook([FromRoute] string provider)
        {
            // placeholder: depending on provider you'll parse request, verify signature, update payment status
            return Ok(new { success = true, provider });
        }
        //private readonly AppDbContext _db;
        //private readonly IMapper _mapper;

        //public PaymentsController(AppDbContext db, IMapper mapper)
        //{
        //    _db = db;
        //    _mapper = mapper;
        //}

        //[HttpGet("{bookingId:guid}")]
        //public async Task<IActionResult> GetByBooking(Guid bookingId, CancellationToken ct)
        //{
        //    var list = await _db.Payments.Where(p => p.BookingId == bookingId && !p.IsDeleted).AsNoTracking().ToListAsync(ct);
        //    return Ok(_mapper.Map<List<PaymentDto>>(list));
        //}

        //[HttpPost]
        //public async Task<IActionResult> Create([FromBody] PaymentCreateDto input, CancellationToken ct)
        //{
        //    var entity = _mapper.Map<Payment>(input);
        //    _db.Payments.Add(entity);

        //    // update booking payment status if needed
        //    var booking = await _db.Bookings.FirstOrDefaultAsync(b => b.Id == input.BookingId, ct);
        //    if (booking != null)
        //    {
        //        booking.PaymentStatus = entity.Status ?? booking.PaymentStatus;
        //    }

        //    await _db.SaveChangesAsync(ct);
        //    return CreatedAtAction(nameof(GetByBooking), new { bookingId = entity.BookingId }, _mapper.Map<PaymentDto>(entity));
        //}
    }
}
