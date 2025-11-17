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
    public class AvailabilitiesController : ControllerBase
    {
        private readonly IAvailabilityService _availabilityService;
        private readonly ILogger<AvailabilitiesController> _logger;

        public AvailabilitiesController(IAvailabilityService availabilityService, ILogger<AvailabilitiesController> logger)
        {
            _availabilityService = availabilityService;
            _logger = logger;
        }

        [HttpPost]
        public async Task<IActionResult> Create([FromBody] AvailabilityCreateDto dto, CancellationToken cancellationToken)
        {
            if (!ModelState.IsValid) return BadRequest(ModelState);

            try
            {
                var created = await _availabilityService.CreateAsync(dto, cancellationToken);
                return CreatedAtAction(nameof(Get), new { id = created.Id }, created);
            }
            catch (ArgumentException aex)
            {
                _logger.LogWarning(aex, "Invalid availability create request");
                return BadRequest(new { error = aex.Message });
            }
            catch (InvalidOperationException iox)
            {
                _logger.LogWarning(iox, "Overlap detected");
                return BadRequest(new { error = iox.Message });
            }
            catch (OperationCanceledException)
            {
                _logger.LogInformation("Create availability cancelled");
                return BadRequest(new { error = "Request cancelled" });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to create availability");
                return BadRequest(new { error = ex.Message });
            }
        }

        [HttpGet("{id:int}")]
        public async Task<IActionResult> Get([FromRoute] int id, CancellationToken cancellationToken)
        {
            var item = await _availabilityService.GetAsync(id, cancellationToken);
            if (item == null) return NotFound();
            return Ok(item);
        }

        [HttpGet("professional/{professionalId:guid}")]
        public async Task<IActionResult> ListByProfessional([FromRoute] Guid professionalId, CancellationToken cancellationToken)
        {
            var list = await _availabilityService.ListByProfessionalAsync(professionalId, cancellationToken);
            return Ok(list);
        }

        [HttpPut("{id:int}")]
        public async Task<IActionResult> Update([FromRoute] int id, [FromBody] AvailabilityUpdateDto dto, CancellationToken cancellationToken)
        {
            if (!ModelState.IsValid) return BadRequest(ModelState);

            try
            {
                var ok = await _availabilityService.UpdateAsync(id, dto, cancellationToken);
                if (!ok) return NotFound();
                return Ok(new { success = true });
            }
            catch (ArgumentException aex)
            {
                _logger.LogWarning(aex, "Invalid update");
                return BadRequest(new { error = aex.Message });
            }
            catch (InvalidOperationException iox)
            {
                _logger.LogWarning(iox, "Overlap detected");
                return BadRequest(new { error = iox.Message });
            }
            catch (OperationCanceledException)
            {
                _logger.LogInformation("Update availability cancelled");
                return BadRequest(new { error = "Request cancelled" });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Update failed");
                return BadRequest(new { error = ex.Message });
            }
        }

        [HttpDelete("{id:int}")]
        public async Task<IActionResult> Delete([FromRoute] int id, CancellationToken cancellationToken)
        {
            try
            {
                var ok = await _availabilityService.DeleteAsync(id, cancellationToken);
                if (!ok) return NotFound();
                return Ok(new { success = true });
            }
            catch (OperationCanceledException)
            {
                _logger.LogInformation("Delete availability cancelled");
                return BadRequest(new { error = "Request cancelled" });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Delete failed");
                return BadRequest(new { error = ex.Message });
            }
        }

        /// <summary>
        /// Quick check — is a slot available for professional (checks availability windows + booking conflicts).
        /// Query: ?start=2025-11-20T09:00:00Z&end=2025-11-20T10:00:00Z
        /// </summary>
        [HttpGet("check/{professionalId:guid}")]
        public async Task<IActionResult> CheckSlot([FromRoute] Guid professionalId, [FromQuery] DateTime start, [FromQuery] DateTime end, CancellationToken cancellationToken)
        {
            try
            {
                var ok = await _availabilityService.IsSlotAvailableForProfessionalAsync(professionalId, start, end, cancellationToken);
                return Ok(new { professionalId, start, end, available = ok });
            }
            catch (OperationCanceledException)
            {
                _logger.LogInformation("Check slot cancelled");
                return BadRequest(new { error = "Request cancelled" });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Slot check failed");
                return BadRequest(new { error = ex.Message });
            }
        }
    }
}
