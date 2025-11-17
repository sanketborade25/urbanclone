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
    public class ServicesController : ControllerBase
    {
        private readonly IServiceService _publicService;
        private readonly IServiceAdminService _adminService;
        private readonly ILogger<ServicesController> _logger;

        public ServicesController(
            IServiceService publicService,
            IServiceAdminService adminService,
            ILogger<ServicesController> logger)
        {
            _publicService = publicService ?? throw new ArgumentNullException(nameof(publicService));
            _adminService = adminService ?? throw new ArgumentNullException(nameof(adminService));
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        }

        // -------------------------
        // Public / Frontend Endpoints
        // -------------------------

        /// <summary>
        /// Search & list services (public/front-end).
        /// Query params:
        ///  - cityId (int)
        ///  - categoryId (int)
        ///  - q (string search text)
        ///  - isActive (bool)
        ///  - page (int), pageSize (int)
        /// </summary>
        [HttpGet]
        [ProducesResponseType(typeof(PagedResult<ServiceListItemDto>), 200)]
        public async Task<IActionResult> Search(
            [FromQuery] int? cityId,
            [FromQuery] int? categoryId,
            [FromQuery] string? q,
            [FromQuery] bool? isActive = true,
            [FromQuery] int page = 1,
            [FromQuery] int pageSize = 20,
            [FromQuery] bool includeOptions = false, 
            bool includeCategoryName = false,
            bool includeCityName = false,
            bool includeProfessionalCount = false,
            CancellationToken cancellationToken = default)
        {
            try
            {
                var result = await _publicService.SearchAsync(
                cityId, categoryId, q, isActive, page, pageSize, includeOptions, includeCategoryName, includeCityName, includeProfessionalCount, cancellationToken);

                return Ok(result);
            }
            catch (OperationCanceledException)
            {
                _logger.LogInformation("Service search cancelled");
                return BadRequest(new { error = "Request cancelled" });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Service search failed");
                return BadRequest(new { error = ex.Message });
            }
        }

        /// <summary>
        /// Get service detail (includes options). Public.
        /// </summary>
        [HttpGet("{id:int}")]
        [ProducesResponseType(typeof(ServiceDetailDto), 200)]
        [ProducesResponseType(404)]
        public async Task<IActionResult> Get([FromRoute] int id, CancellationToken cancellationToken)
        {
            try
            {
                var svc = await _publicService.GetByIdAsync(id, cancellationToken);
                if (svc == null) return NotFound();
                return Ok(svc);
            }
            catch (OperationCanceledException)
            {
                _logger.LogInformation("Get service detail cancelled");
                return BadRequest(new { error = "Request cancelled" });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Get service detail failed for id {ServiceId}", id);
                return BadRequest(new { error = ex.Message });
            }
        }

        /// <summary>
        /// List services for a category (public).
        /// </summary>
        [HttpGet("~/api/categories/{categoryId:int}/services")]
        [ProducesResponseType(typeof(PagedResult<ServiceListItemDto>), 200)]
        public async Task<IActionResult> GetByCategory([FromRoute] int categoryId, [FromQuery] int page = 1, [FromQuery] int pageSize = 20, bool includeOptions = false, bool includeCategoryName = false,
            bool includeCityName = false,
            bool includeProfessionalCount = false, CancellationToken cancellationToken = default)
        {
            try
            {
                var result = await _publicService.GetByCategoryAsync(categoryId, page, pageSize, includeOptions,
                    cancellationToken);
                return Ok(result);
            }
            catch (OperationCanceledException)
            {
                _logger.LogInformation("GetByCategory cancelled");
                return BadRequest(new { error = "Request cancelled" });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Get services by category failed for category {CategoryId}", categoryId);
                return BadRequest(new { error = ex.Message });
            }
        }

        // -------------------------
        // Admin / CRUD Endpoints
        // -------------------------
        // Add [Authorize(Roles="Admin")] to these endpoints when you re-enable JWT

        /// <summary>
        /// Admin: get all services (no paging by default).
        /// </summary>
        [HttpGet("admin")]
        [ProducesResponseType(typeof(List<ServiceListItemDto>), 200)]
        public async Task<IActionResult> GetAllAdmin(CancellationToken cancellationToken = default)
        {
            try
            {
                var list = await _adminService.GetAllAsync(cancellationToken);
                return Ok(list);
            }
            catch (OperationCanceledException)
            {
                _logger.LogInformation("Admin GetAll services cancelled");
                return BadRequest(new { error = "Request cancelled" });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Admin: failed to get services");
                return BadRequest(new { error = ex.Message });
            }
        }

        /// <summary>
        /// Admin: create a new service.
        /// </summary>
        [HttpPost]
        [ProducesResponseType(typeof(ServiceDetailDto), 201)]
        [ProducesResponseType(400)]
        public async Task<IActionResult> Create([FromBody] ServiceCreateDto dto, CancellationToken cancellationToken = default)
        {
            if (!ModelState.IsValid) return BadRequest(ModelState);

            try
            {
                var created = await _adminService.CreateAsync(dto, cancellationToken);
                return CreatedAtAction(nameof(Get), new { id = created.Id }, created);
            }
            catch (ArgumentException aex)
            {
                _logger.LogWarning(aex, "Admin: invalid service create");
                return BadRequest(new { error = aex.Message });
            }
            catch (OperationCanceledException)
            {
                _logger.LogInformation("Admin create service cancelled");
                return BadRequest(new { error = "Request cancelled" });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Admin: failed to create service");
                return BadRequest(new { error = ex.Message });
            }
        }

        /// <summary>
        /// Admin: update existing service.
        /// </summary>
        [HttpPut("{id:int}")]
        [ProducesResponseType(200)]
        [ProducesResponseType(400)]
        [ProducesResponseType(404)]
        public async Task<IActionResult> Update([FromRoute] int id, [FromBody] ServiceUpdateDto dto, CancellationToken cancellationToken = default)
        {
            if (!ModelState.IsValid) return BadRequest(ModelState);

            try
            {
                var ok = await _adminService.UpdateAsync(id, dto, cancellationToken);
                if (!ok) return NotFound();
                return Ok(new { success = true });
            }
            catch (ArgumentException aex)
            {
                _logger.LogWarning(aex, "Admin: invalid service update for id {ServiceId}", id);
                return BadRequest(new { error = aex.Message });
            }
            catch (OperationCanceledException)
            {
                _logger.LogInformation("Admin update service cancelled");
                return BadRequest(new { error = "Request cancelled" });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Admin: failed to update service id {ServiceId}", id);
                return BadRequest(new { error = ex.Message });
            }
        }

        /// <summary>
        /// Admin: delete (soft-delete) a service.
        /// </summary>
        [HttpDelete("{id:int}")]
        [ProducesResponseType(200)]
        [ProducesResponseType(404)]
        public async Task<IActionResult> Delete([FromRoute] int id, CancellationToken cancellationToken = default)
        {
            try
            {
                var ok = await _adminService.DeleteAsync(id, cancellationToken);
                if (!ok) return NotFound();
                return Ok(new { success = true });
            }
            catch (OperationCanceledException)
            {
                _logger.LogInformation("Admin delete service cancelled");
                return BadRequest(new { error = "Request cancelled" });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Admin: failed to delete service id {ServiceId}", id);
                return BadRequest(new { error = ex.Message });
            }
        }

        /// <summary>
        /// Top services by booking count (public).
        /// GET /api/services/top?limit=10
        /// </summary>
        [HttpGet("top")]
        [ProducesResponseType(typeof(List<ServiceListItemDto>), 200)]
        public async Task<IActionResult> Top([FromQuery] int limit = 10, CancellationToken cancellationToken = default)
        {
            try
            {
                var list = await _publicService.TopServicesAsync(limit, cancellationToken);
                return Ok(list);
            }
            catch (OperationCanceledException)
            {
                _logger.LogInformation("Top services request cancelled");
                return BadRequest(new { error = "Request cancelled" });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Top services failed");
                return BadRequest(new { error = ex.Message });
            }
        }

    }
}
