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
}
