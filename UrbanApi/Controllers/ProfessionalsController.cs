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
    public class ProfessionalsController : ControllerBase
    {
        private readonly AppDbContext _db;
        private readonly IMapper _mapper;
        private readonly IProfessionalService _professionalService;
        private readonly IProfessionalOnboardingService _onboarding;

        public ProfessionalsController(AppDbContext db, IMapper mapper, IProfessionalService professionalService, IProfessionalOnboardingService onboarding)
        {
            _db = db;
            _mapper = mapper;
            _professionalService = professionalService;
            _onboarding = onboarding;
        }

        [HttpGet]
        public async Task<IActionResult> GetAll([FromQuery] int? cityId, CancellationToken ct)
        {
            var q = _db.Professionals.Where(p => !p.IsDeleted);
            if (cityId.HasValue) q = q.Where(p => p.CityId == cityId.Value);
            var list = await q.AsNoTracking().ToListAsync(ct);
            return Ok(_mapper.Map<List<ProfessionalDto>>(list));
        }

        [HttpGet("{id:guid}")]
        public async Task<IActionResult> Get(Guid id, CancellationToken ct)
        {
            var pro = await _db.Professionals.AsNoTracking().FirstOrDefaultAsync(p => p.Id == id && !p.IsDeleted, ct);
            if (pro == null) return NotFound();
            return Ok(_mapper.Map<ProfessionalDto>(pro));
        }

        [HttpPost]
        public async Task<IActionResult> Create([FromBody] ProfessionalCreateDto input, CancellationToken ct)
        {
            var entity = _mapper.Map<Professional>(input);
            _db.Professionals.Add(entity);
            await _db.SaveChangesAsync(ct);
            return CreatedAtAction(nameof(Get), new { id = entity.Id }, _mapper.Map<ProfessionalDto>(entity));
        }

        [HttpPut("{id:guid}")]
        public async Task<IActionResult> Update(Guid id, [FromBody] ProfessionalCreateDto input, CancellationToken ct)
        {
            var entity = await _db.Professionals.FirstOrDefaultAsync(p => p.Id == id && !p.IsDeleted, ct);
            if (entity == null) return NotFound();
            _mapper.Map(input, entity);
            entity.UpdatedAt = DateTime.UtcNow;
            await _db.SaveChangesAsync(ct);
            return NoContent();
        }

        [HttpDelete("{id:guid}")]
        public async Task<IActionResult> Delete(Guid id, CancellationToken ct)
        {
            var entity = await _db.Professionals.FirstOrDefaultAsync(p => p.Id == id && !p.IsDeleted, ct);
            if (entity == null) return NotFound();
            entity.IsDeleted = true;
            entity.UpdatedAt = DateTime.UtcNow;
            await _db.SaveChangesAsync(ct);
            return NoContent();
        }

        /// <summary>
        /// Professional summary: rating, reviewCount, reviewCountByRating, recentReviews.
        /// Example response included in XML `<example>` block below (used by some Swagger doc generators).
        /// GET /api/professionals/{id}/summary?recent=5
        /// </summary>
        /// <param name="id">Professional Id (GUID)</param>
        /// <param name="recent">Number of recent reviews to return (default 5)</param>
        /// <param name="cancellationToken">Cancellation token</param>
        /// <returns>ProfessionalSummaryDto</returns>
        /// <example>
        /// {
        ///   "professionalId": "3f2e9d40-7f9a-4a3b-9c1d-2d5d9a9b8e1a",
        ///   "rating": 4.75,
        ///   "reviewCount": 12,
        ///   "reviewCountByRating": { "1": 0, "2": 0, "3": 1, "4": 2, "5": 9 },
        ///   "recentReviews": [
        ///     {
        ///       "id": 123,
        ///       "bookingId": "b4f3a9d4-1a2b-4c3d-9e7f-1234567890ab",
        ///       "professionalId": "3f2e9d40-7f9a-4a3b-9c1d-2d5d9a9b8e1a",
        ///       "userId": "a1b2c3d4-5e6f-7a8b-9c0d-abcdef123456",
        ///       "rating": 5,
        ///       "comment": "Great service, on time and polite.",
        ///       "createdAt": "2025-11-10T09:30:00Z",
        ///       "updatedAt": null
        ///     },
        ///     {
        ///       "id": 122,
        ///       "bookingId": "f1e2d3c4-5b6a-7c8d-9e0f-abcdef654321",
        ///       "professionalId": "3f2e9d40-7f9a-4a3b-9c1d-2d5d9a9b8e1a",
        ///       "userId": "11112222-3333-4444-5555-666677778888",
        ///       "rating": 4,
        ///       "comment": "Good work but slightly late.",
        ///       "createdAt": "2025-11-08T14:12:00Z",
        ///       "updatedAt": null
        ///     }
        ///   ]
        /// }
        /// </example>
        [HttpGet("{id:guid}/summary")]
        [Produces("application/json")]
        [ProducesResponseType(typeof(ProfessionalSummaryDto), 200)]
        [ProducesResponseType(404)]
        public async Task<IActionResult> GetSummary([FromRoute] Guid id, [FromQuery] int recent = 5, CancellationToken cancellationToken = default)
        {
            try
            {
                var summary = await _professionalService.GetProfessionalSummaryAsync(id, recent, cancellationToken);
                if (summary == null) return NotFound();
                return Ok(summary);
            }
            catch (OperationCanceledException)
            {
                return BadRequest(new { error = "Request cancelled" });
            }
            catch (Exception ex)
            {
                return BadRequest(new { error = ex.Message });
            }
        }

        ///// <summary>
        ///// Register a professional (basic info). User must exist.
        ///// </summary>
        //[HttpPost("register")]
        //[ProducesResponseType(typeof(ProfessionalDto), 201)]
        //[ProducesResponseType(400)]
        //public async Task<IActionResult> Register([FromBody] ProfessionalRegisterDto dto, CancellationToken cancellationToken)
        //{
        //    if (!ModelState.IsValid) return BadRequest(ModelState);

        //    try
        //    {
        //        var prof = await _onboarding.RegisterProfessionalAsync(dto, cancellationToken);
        //        return CreatedAtAction(nameof(GetDocuments), new { professionalId = prof.Id }, prof);
        //    }
        //    catch (ArgumentException aex)
        //    {
        //        return BadRequest(new { error = aex.Message });
        //    }
        //    catch (OperationCanceledException)
        //    {
        //        return BadRequest(new { error = "Request cancelled" });
        //    }
        //    catch (Exception ex)
        //    {
        //        return BadRequest(new { error = ex.Message });
        //    }
        //}

        ///// <summary>
        ///// Upload KYC document for professional (multipart/form-data).
        ///// </summary>
        //[HttpPost("professionals/{professionalId:guid}/documents")]
        //[ProducesResponseType(typeof(DocumentUploadResultDto), 201)]
        //[ProducesResponseType(400)]
        //public async Task<IActionResult> UploadDocument([FromRoute] Guid professionalId, [FromForm] IFormFile file, [FromForm] string documentType, CancellationToken cancellationToken)
        //{
        //    try
        //    {
        //        var result = await _onboarding.UploadDocumentAsync(professionalId, file, documentType, cancellationToken);
        //        return CreatedAtAction(nameof(GetDocuments), new { professionalId = professionalId }, result);
        //    }
        //    catch (ArgumentException aex)
        //    {
        //        return BadRequest(new { error = aex.Message });
        //    }
        //    catch (OperationCanceledException)
        //    {
        //        return BadRequest(new { error = "Request cancelled" });
        //    }
        //    catch (Exception ex)
        //    {
        //        return BadRequest(new { error = ex.Message });
        //    }
        //}

        ///// <summary>
        ///// List documents for a professional.
        ///// </summary>
        //[HttpGet("professionals/{professionalId:guid}/documents")]
        //public async Task<IActionResult> GetDocuments([FromRoute] Guid professionalId, CancellationToken cancellationToken)
        //{
        //    var list = await _onboarding.ListDocumentsForProfessionalAsync(professionalId, cancellationToken);
        //    return Ok(list);
        //}

        ///// <summary>
        ///// Download a document (streams file). Response is octet-stream or appropriate mime.
        ///// </summary>
        //[HttpGet("documents/{documentId:int}/download")]
        //public async Task<IActionResult> DownloadDocument([FromRoute] int documentId, CancellationToken cancellationToken)
        //{
        //    try
        //    {
        //        var fs = await _onboarding.DownloadDocumentStreamAsync(documentId, cancellationToken);
        //        if (fs == null) return NotFound();

        //        // determine content type by extension (simple), you may use FileExtensionContentTypeProvider
        //        var fileName = System.IO.Path.GetFileName(fs.Name);
        //        return File(fs, "application/octet-stream", fileName);
        //    }
        //    catch (OperationCanceledException)
        //    {
        //        return BadRequest(new { error = "Request cancelled" });
        //    }
        //    catch (Exception ex)
        //    {
        //        return BadRequest(new { error = ex.Message });
        //    }
        //}

        ///// <summary>
        ///// Admin: approve or reject a document.
        ///// Approve -> marks professional.IsVerified = true
        ///// Reject -> soft-deletes the document
        ///// </summary>
        //[HttpPost("documents/{documentId:int}/review")]
        //public async Task<IActionResult> ReviewDocument([FromRoute] int documentId, [FromBody] DocumentApproveDto dto, CancellationToken cancellationToken)
        //{
        //    try
        //    {
        //        if (dto.Approve)
        //        {
        //            var ok = await _onboarding.ApproveDocumentAsync(documentId, dto, cancellationToken);
        //            if (!ok) return NotFound();
        //            return Ok(new { success = true });
        //        }
        //        else
        //        {
        //            var ok = await _onboarding.RejectDocumentAsync(documentId, dto.Note, cancellationToken);
        //            if (!ok) return NotFound();
        //            return Ok(new { success = true });
        //        }
        //    }
        //    catch (ArgumentException aex)
        //    {
        //        return BadRequest(new { error = aex.Message });
        //    }
        //    catch (OperationCanceledException)
        //    {
        //        return BadRequest(new { error = "Request cancelled" });
        //    }
        //    catch (Exception ex)
        //    {
        //        return BadRequest(new { error = ex.Message });
        //    }
        //}

    }
}
