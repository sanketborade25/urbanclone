using AutoMapper;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using UrbanApi.Data;
using UrbanApi.Dto;
using UrbanApi.Services.Interfaces;

namespace UrbanApi.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class ProfessionalOnboardingController : ControllerBase
    {
        private readonly IMapper _mapper;
        private readonly IProfessionalOnboardingService _onboarding;

        public ProfessionalOnboardingController(AppDbContext db, IMapper mapper, IProfessionalOnboardingService onboarding)
        {
            _mapper = mapper;
            _onboarding = onboarding;
        }


        /// <summary>
        /// Register a professional (basic info). User must exist.
        /// </summary>
        [HttpPost("register")]
        [ProducesResponseType(typeof(ProfessionalDto), 201)]
        [ProducesResponseType(400)]
        public async Task<IActionResult> Register([FromBody] ProfessionalRegisterDto dto, CancellationToken cancellationToken)
        {
            if (!ModelState.IsValid) return BadRequest(ModelState);

            try
            {
                var prof = await _onboarding.RegisterProfessionalAsync(dto, cancellationToken);
                return CreatedAtAction(nameof(GetDocuments), new { professionalId = prof.Id }, prof);
            }
            catch (ArgumentException aex)
            {
                return BadRequest(new { error = aex.Message });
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

        /// <summary>
        /// Upload KYC document for professional (multipart/form-data).
        /// </summary>
        [HttpPost("professionals/{professionalId:guid}/documents")]
        [Consumes("multipart/form-data")]
        [ProducesResponseType(typeof(DocumentUploadResultDto), 201)]
        [ProducesResponseType(400)]
        public async Task<IActionResult> UploadDocument(
            [FromRoute] Guid professionalId,
            [FromForm] DocumentUploadDto dto,
            CancellationToken cancellationToken)
        {
            try
            {
                var result = await _onboarding.UploadDocumentAsync(professionalId, dto.File, dto.DocumentType, cancellationToken);
                return CreatedAtAction(nameof(GetDocuments), new { professionalId = professionalId }, result);
            }
            catch (ArgumentException aex)
            {
                return BadRequest(new { error = aex.Message });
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


        /// <summary>
        /// List documents for a professional.
        /// </summary>
        [HttpGet("professionals/{professionalId:guid}/documents")]
        public async Task<IActionResult> GetDocuments([FromRoute] Guid professionalId, CancellationToken cancellationToken)
        {
            var list = await _onboarding.ListDocumentsForProfessionalAsync(professionalId, cancellationToken);
            return Ok(list);
        }

        /// <summary>
        /// Download a document (streams file). Response is octet-stream or appropriate mime.
        /// </summary>
        [HttpGet("documents/{documentId:int}/download")]
        public async Task<IActionResult> DownloadDocument([FromRoute] int documentId, CancellationToken cancellationToken)
        {
            try
            {
                var fs = await _onboarding.DownloadDocumentStreamAsync(documentId, cancellationToken);
                if (fs == null) return NotFound();

                // determine content type by extension (simple), you may use FileExtensionContentTypeProvider
                var fileName = System.IO.Path.GetFileName(fs.Name);
                return File(fs, "application/octet-stream", fileName);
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

        /// <summary>
        /// Admin: approve or reject a document.
        /// Approve -> marks professional.IsVerified = true
        /// Reject -> soft-deletes the document
        /// </summary>
        [HttpPost("documents/{documentId:int}/review")]
        public async Task<IActionResult> ReviewDocument([FromRoute] int documentId, [FromBody] DocumentApproveDto dto, CancellationToken cancellationToken)
        {
            try
            {
                if (dto.Approve)
                {
                    var ok = await _onboarding.ApproveDocumentAsync(documentId, dto, cancellationToken);
                    if (!ok) return NotFound();
                    return Ok(new { success = true });
                }
                else
                {
                    var ok = await _onboarding.RejectDocumentAsync(documentId, dto.Note, cancellationToken);
                    if (!ok) return NotFound();
                    return Ok(new { success = true });
                }
            }
            catch (ArgumentException aex)
            {
                return BadRequest(new { error = aex.Message });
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
    }
}
