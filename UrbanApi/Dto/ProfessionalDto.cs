using System;

namespace UrbanApi.Dto
{
    public class ProfessionalDto
    {
        public Guid Id { get; set; }
        public Guid UserId { get; set; }
        public string? DisplayName { get; set; }
        public decimal Rating { get; set; }
        public bool IsVerified { get; set; }
        public int? CityId { get; set; }
    }

    public class ProfessionalCreateDto
    {
        public Guid UserId { get; set; }
        public string? DisplayName { get; set; }
        public int? CityId { get; set; }
    }
    public class AssignProfessionalDto
    {
        public Guid ProfessionalId { get; set; }
    }
    public class ProfessionalSummaryDto
    {
        public Guid ProfessionalId { get; set; }
        public decimal Rating { get; set; }          // decimal(3,2) from Professional.Rating
        public int ReviewCount { get; set; }

        // Keys are star values (1..5), values are counts
        public Dictionary<int, int> ReviewCountByRating { get; set; } = new();

        public List<ReviewDto> RecentReviews { get; set; } = new();
    }

    public class ProfessionalRegisterDto
    {
        public Guid UserId { get; set; }           // must be existing User Id
        public string? DisplayName { get; set; }
        public string? Bio { get; set; }
        public int? CityId { get; set; }
    }

    public class DocumentUploadResultDto
    {
        public int Id { get; set; }
        public Guid? ProfessionalId { get; set; }
        public Guid? UserId { get; set; }
        public string FileName { get; set; } = string.Empty;
        public string FilePath { get; set; } = string.Empty; // relative path stored
        public string? DocumentType { get; set; }
        public DateTime CreatedAt { get; set; }
    }

    // Admin action
    public class DocumentApproveDto
    {
        public bool Approve { get; set; }
        public string? Note { get; set; }
    }

    // Used with [FromForm] for multipart/form-data uploads so Swashbuckle can describe the endpoint.
    public class DocumentUploadDto
    {
        public IFormFile File { get; set; } = default!;
        public string DocumentType { get; set; } = string.Empty;
    }
}
