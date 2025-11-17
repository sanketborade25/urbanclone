using AutoMapper;
using Microsoft.EntityFrameworkCore;
using UrbanApi.Data;
using UrbanApi.Dto;
using UrbanApi.Models;
using UrbanApi.Services.Interfaces;

namespace UrbanApi.Services.Implementations
{
    public class ReviewService : IReviewService
    {
        private readonly AppDbContext _db;
        private readonly IMapper _mapper;

        public ReviewService(AppDbContext db, IMapper mapper)
        {
            _db = db ?? throw new ArgumentNullException(nameof(db));
            _mapper = mapper ?? throw new ArgumentNullException(nameof(mapper));
        }

        public async Task<ReviewDto> CreateAsync(ReviewCreateDto dto, CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();

            // Validate rating
            if (dto.Rating < 1 || dto.Rating > 5) throw new ArgumentException("Rating must be between 1 and 5");

            // Check booking exists and is Completed and belongs to user
            var booking = await _db.Bookings
                .AsNoTracking()
                .FirstOrDefaultAsync(b => b.Id == dto.BookingId && !b.IsDeleted, cancellationToken);

            if (booking == null) throw new ArgumentException("Booking not found");
            if (booking.UserId != dto.UserId) throw new InvalidOperationException("User did not make this booking");
            if (!string.Equals(booking.Status, "Completed", StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException("Cannot review a booking that is not Completed");

            // One review per booking rule
            var existing = await _db.Reviews.AnyAsync(r => r.BookingId == dto.BookingId && !r.IsDeleted, cancellationToken);
            if (existing) throw new InvalidOperationException("A review for this booking already exists");

            // Professional must exist
            var prof = await _db.Professionals.FirstOrDefaultAsync(p => p.Id == dto.ProfessionalId && !p.IsDeleted, cancellationToken);
            if (prof == null) throw new ArgumentException("Professional not found");

            var review = new Review
            {
                BookingId = dto.BookingId,
                ProfessionalId = dto.ProfessionalId,
                UserId = dto.UserId,
                Rating = dto.Rating,
                Comment = dto.Comment,
                CreatedAt = DateTime.UtcNow,
                IsDeleted = false
            };

            await using var tx = await _db.Database.BeginTransactionAsync(cancellationToken);
            try
            {
                _db.Reviews.Add(review);
                await _db.SaveChangesAsync(cancellationToken);

                // Recalculate professional rating
                await RecalculateProfessionalRatingAsync(prof.Id, cancellationToken);

                await tx.CommitAsync(cancellationToken);

                return _mapper.Map<ReviewDto>(review);
            }
            catch
            {
                try { await tx.RollbackAsync(cancellationToken); } catch { /* ignore */ }
                throw;
            }
        }

        public async Task<ReviewDto?> GetByIdAsync(int id, CancellationToken cancellationToken = default)
        {
            var r = await _db.Reviews
                .AsNoTracking()
                .FirstOrDefaultAsync(x => x.Id == id && !x.IsDeleted, cancellationToken);

            return r == null ? null : _mapper.Map<ReviewDto>(r);
        }

        public async Task<List<ReviewDto>> GetByProfessionalAsync(Guid professionalId, int page = 1, int pageSize = 20, CancellationToken cancellationToken = default)
        {
            var q = _db.Reviews
                .AsNoTracking()
                .Where(r => r.ProfessionalId == professionalId && !r.IsDeleted)
                .OrderByDescending(r => r.CreatedAt);

            var list = await q.Skip((page - 1) * pageSize).Take(pageSize).ToListAsync(cancellationToken);
            return _mapper.Map<List<ReviewDto>>(list);
        }

        public async Task<List<ReviewDto>> GetByUserAsync(Guid userId, int page = 1, int pageSize = 20, CancellationToken cancellationToken = default)
        {
            var q = _db.Reviews
                .AsNoTracking()
                .Where(r => r.UserId == userId && !r.IsDeleted)
                .OrderByDescending(r => r.CreatedAt);

            var list = await q.Skip((page - 1) * pageSize).Take(pageSize).ToListAsync(cancellationToken);
            return _mapper.Map<List<ReviewDto>>(list);
        }

        public async Task<bool> UpdateAsync(int id, ReviewUpdateDto dto, CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();

            if (dto.Rating < 1 || dto.Rating > 5) throw new ArgumentException("Rating must be between 1 and 5");

            var review = await _db.Reviews.FirstOrDefaultAsync(r => r.Id == id && !r.IsDeleted, cancellationToken);
            if (review == null) return false;

            review.Rating = dto.Rating;
            review.Comment = dto.Comment;
            review.UpdatedAt = DateTime.UtcNow;

            await using var tx = await _db.Database.BeginTransactionAsync(cancellationToken);
            try
            {
                await _db.SaveChangesAsync(cancellationToken);

                // Recalculate professional rating
                await RecalculateProfessionalRatingAsync(review.ProfessionalId, cancellationToken);

                await tx.CommitAsync(cancellationToken);
                return true;
            }
            catch
            {
                try { await tx.RollbackAsync(cancellationToken); } catch { }
                throw;
            }
        }

        public async Task<bool> DeleteAsync(int id, CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();

            var review = await _db.Reviews.FirstOrDefaultAsync(r => r.Id == id && !r.IsDeleted, cancellationToken);
            if (review == null) return false;

            // Soft delete
            review.IsDeleted = true;
            review.UpdatedAt = DateTime.UtcNow;

            await using var tx = await _db.Database.BeginTransactionAsync(cancellationToken);
            try
            {
                await _db.SaveChangesAsync(cancellationToken);

                // Recalculate professional rating
                await RecalculateProfessionalRatingAsync(review.ProfessionalId, cancellationToken);

                await tx.CommitAsync(cancellationToken);
                return true;
            }
            catch
            {
                try { await tx.RollbackAsync(cancellationToken); } catch { }
                throw;
            }
        }

        // Recomputes average rating (decimal(3,2)) from non-deleted reviews
        private async Task RecalculateProfessionalRatingAsync(Guid professionalId, CancellationToken cancellationToken)
        {
            // Compute average rating
            var stats = await _db.Reviews
                .AsNoTracking()
                .Where(r => r.ProfessionalId == professionalId && !r.IsDeleted)
                .GroupBy(r => r.ProfessionalId)
                .Select(g => new
                {
                    Count = g.Count(),
                    Average = g.Average(r => (double)r.Rating)
                })
                .FirstOrDefaultAsync(cancellationToken);

            var prof = await _db.Professionals.FirstOrDefaultAsync(p => p.Id == professionalId && !p.IsDeleted, cancellationToken);
            if (prof == null) return;

            if (stats == null || stats.Count == 0)
            {
                prof.Rating = 0m;
            }
            else
            {
                // round to 2 decimals and cap at 5.00
                var avg = Math.Round(stats.Average, 2);
                prof.Rating = Convert.ToDecimal(Math.Min(avg, 5.0));
            }

            prof.UpdatedAt = DateTime.UtcNow;
            await _db.SaveChangesAsync(cancellationToken);
        }
    }
}
