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
    public class ReviewsController : ControllerBase
    {
        private readonly IReviewService _reviewService;
        private readonly ILogger<ReviewsController> _logger;

        public ReviewsController(IReviewService reviewService, ILogger<ReviewsController> logger)
        {
            _reviewService = reviewService;
            _logger = logger;
        }

        [HttpPost]
        public async Task<IActionResult> Create([FromBody] ReviewCreateDto dto, CancellationToken cancellationToken)
        {
            if (!ModelState.IsValid) return BadRequest(ModelState);
            try
            {
                var created = await _reviewService.CreateAsync(dto, cancellationToken);
                return CreatedAtAction(nameof(GetById), new { id = created.Id }, created);
            }
            catch (ArgumentException aex)
            {
                _logger.LogWarning(aex, "Invalid review create");
                return BadRequest(new { error = aex.Message });
            }
            catch (InvalidOperationException iox)
            {
                _logger.LogWarning(iox, "Cannot create review");
                return BadRequest(new { error = iox.Message });
            }
            catch (OperationCanceledException)
            {
                _logger.LogInformation("Create review cancelled");
                return BadRequest(new { error = "Request cancelled" });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Create review failed");
                return BadRequest(new { error = ex.Message });
            }
        }

        [HttpGet("{id:int}")]
        public async Task<IActionResult> GetById([FromRoute] int id, CancellationToken cancellationToken)
        {
            var r = await _reviewService.GetByIdAsync(id, cancellationToken);
            if (r == null) return NotFound();
            return Ok(r);
        }

        [HttpGet("professional/{professionalId:guid}")]
        public async Task<IActionResult> GetByProfessional([FromRoute] Guid professionalId, [FromQuery] int page = 1, [FromQuery] int pageSize = 20, CancellationToken cancellationToken = default)
        {
            var list = await _reviewService.GetByProfessionalAsync(professionalId, page, pageSize, cancellationToken);
            return Ok(list);
        }

        [HttpGet("user/{userId:guid}")]
        public async Task<IActionResult> GetByUser([FromRoute] Guid userId, [FromQuery] int page = 1, [FromQuery] int pageSize = 20, CancellationToken cancellationToken = default)
        {
            var list = await _reviewService.GetByUserAsync(userId, page, pageSize, cancellationToken);
            return Ok(list);
        }

        [HttpPut("{id:int}")]
        public async Task<IActionResult> Update([FromRoute] int id, [FromBody] ReviewUpdateDto dto, CancellationToken cancellationToken)
        {
            if (!ModelState.IsValid) return BadRequest(ModelState);
            try
            {
                var ok = await _reviewService.UpdateAsync(id, dto, cancellationToken);
                if (!ok) return NotFound();
                return Ok(new { success = true });
            }
            catch (ArgumentException aex)
            {
                _logger.LogWarning(aex, "Invalid update");
                return BadRequest(new { error = aex.Message });
            }
            catch (OperationCanceledException)
            {
                _logger.LogInformation("Update review cancelled");
                return BadRequest(new { error = "Request cancelled" });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Update review failed");
                return BadRequest(new { error = ex.Message });
            }
        }

        [HttpDelete("{id:int}")]
        public async Task<IActionResult> Delete([FromRoute] int id, CancellationToken cancellationToken)
        {
            try
            {
                var ok = await _reviewService.DeleteAsync(id, cancellationToken);
                if (!ok) return NotFound();
                return Ok(new { success = true });
            }
            catch (OperationCanceledException)
            {
                _logger.LogInformation("Delete review cancelled");
                return BadRequest(new { error = "Request cancelled" });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Delete review failed");
                return BadRequest(new { error = ex.Message });
            }
        }
    }
}
