using AutoMapper;
using Microsoft.EntityFrameworkCore;
using UrbanApi.Data;
using UrbanApi.Dto;
using UrbanApi.Services.Interfaces;

namespace UrbanApi.Services.Implementations
{
    public class ProfessionalService : IProfessionalService
    {
        private readonly AppDbContext _db;
        private readonly IMapper _mapper;

        public ProfessionalService(AppDbContext db, IMapper mapper)
        {
            //_db = db ?? throw new ArgumentNullException(nameof(db));
            //_mapper = mapper ?? throw new ArgumentNullException(nameof(mapper));
            _db = db ?? throw new ArgumentNullException(nameof(db));
            _mapper = mapper ?? throw new ArgumentNullException(nameof(mapper));
        }

        public async Task<ProfessionalSummaryDto?> GetProfessionalSummaryAsync(Guid professionalId, int recentCount = 5, CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();

            // Load professional basic info (rating)
            var prof = await _db.Professionals
                .AsNoTracking()
                .FirstOrDefaultAsync(p => p.Id == professionalId && !p.IsDeleted, cancellationToken);

            if (prof == null) return null;

            // Review count
            var reviewCount = await _db.Reviews
                .AsNoTracking()
                .Where(r => r.ProfessionalId == professionalId && !r.IsDeleted)
                .CountAsync(cancellationToken);

            // Recent reviews (map to ReviewDto via AutoMapper)
            var recentReviews = await _db.Reviews
                .AsNoTracking()
                .Where(r => r.ProfessionalId == professionalId && !r.IsDeleted)
                .OrderByDescending(r => r.CreatedAt)
                .Take(recentCount)
                .ToListAsync(cancellationToken);

            var recentDtos = _mapper.Map<List<ReviewDto>>(recentReviews);

            // Compute counts per rating (1..5) using a grouped DB query
            var grouped = await _db.Reviews
                .AsNoTracking()
                .Where(r => r.ProfessionalId == professionalId && !r.IsDeleted)
                .GroupBy(r => r.Rating)
                .Select(g => new { Rating = g.Key, Count = g.Count() })
                .ToListAsync(cancellationToken);

            // Ensure keys 1..5 exist with 0 default
            var ratingCounts = new Dictionary<int, int> { { 1, 0 }, { 2, 0 }, { 3, 0 }, { 4, 0 }, { 5, 0 } };
            foreach (var g in grouped)
            {
                if (g.Rating >= 1 && g.Rating <= 5)
                    ratingCounts[g.Rating] = g.Count;
            }

            var summary = new ProfessionalSummaryDto
            {
                ProfessionalId = professionalId,
                Rating = prof.Rating,
                ReviewCount = reviewCount,
                ReviewCountByRating = ratingCounts,
                RecentReviews = recentDtos
            };

            return summary;
        }
    }
}
