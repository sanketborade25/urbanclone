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
    public class CouponsController : ControllerBase
    {
        private readonly ICouponService _couponService;
        private readonly ILogger<CouponsController> _logger;

        public CouponsController(ICouponService couponService, ILogger<CouponsController> logger)
        {
            _couponService = couponService;
            _logger = logger;
        }

        // Public: apply coupon (calculation only)
        [HttpPost("apply")]
        [ProducesResponseType(typeof(CouponApplyResultDto), 200)]
        [ProducesResponseType(400)]
        public async Task<IActionResult> Apply([FromBody] CouponApplyDto dto, CancellationToken cancellationToken)
        {
            try
            {
                var res = await _couponService.ValidateAndCalculateAsync(dto, cancellationToken);
                return Ok(res);
            }
            catch (OperationCanceledException)
            {
                _logger.LogInformation("Coupon apply cancelled");
                return BadRequest(new { error = "Request cancelled" });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Coupon apply failed");
                return BadRequest(new { error = ex.Message });
            }
        }

        // Admin CRUD (protect with [Authorize(Roles="Admin")] when JWT enabled)

        [HttpPost]
        public async Task<IActionResult> Create([FromBody] CouponCreateDto dto, CancellationToken cancellationToken)
        {
            try
            {
                var created = await _couponService.CreateAsync(dto, cancellationToken);
                return CreatedAtAction(nameof(GetById), new { id = created.Id }, created);
            }
            catch (ArgumentException aex)
            {
                return BadRequest(new { error = aex.Message });
            }
        }

        [HttpGet("{id:int}")]
        public async Task<IActionResult> GetById(int id, CancellationToken cancellationToken)
        {
            var c = await _couponService.GetByIdAsync(id, cancellationToken);
            if (c == null) return NotFound();
            return Ok(c);
        }

        [HttpPut("{id:int}")]
        public async Task<IActionResult> Update(int id, [FromBody] CouponUpdateDto dto, CancellationToken cancellationToken)
        {
            try
            {
                var ok = await _couponService.UpdateAsync(id, dto, cancellationToken);
                if (!ok) return NotFound();
                return Ok(new { success = true });
            }
            catch (ArgumentException aex)
            {
                return BadRequest(new { error = aex.Message });
            }
        }

        [HttpDelete("{id:int}")]
        public async Task<IActionResult> Delete(int id, CancellationToken cancellationToken)
        {
            var ok = await _couponService.DeleteAsync(id, cancellationToken);
            if (!ok) return NotFound();
            return Ok(new { success = true });
        }

        //[HttpGet("{code}")]
        //public async Task<IActionResult> Validate(string code, CancellationToken ct)
        //{
        //    var coupon = await _db.Coupons.AsNoTracking().FirstOrDefaultAsync(c => c.Code == code && c.IsActive, ct);
        //    if (coupon == null) return NotFound();
        //    return Ok(_mapper.Map<CouponDto>(coupon));
        //}

        //[HttpPost]
        //public async Task<IActionResult> Create([FromBody] CouponCreateDto input, CancellationToken ct)
        //{
        //    var entity = _mapper.Map<Coupon>(input);
        //    _db.Coupons.Add(entity);
        //    await _db.SaveChangesAsync(ct);
        //    return CreatedAtAction(nameof(Validate), new { code = entity.Code }, _mapper.Map<CouponDto>(entity));
        //}
    }
}
