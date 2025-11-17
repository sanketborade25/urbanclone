using AutoMapper;
using Microsoft.EntityFrameworkCore;
using UrbanApi.Data;
using UrbanApi.Dto;
using UrbanApi.Models;
using UrbanApi.Services.Interfaces;

namespace UrbanApi.Services.Implementations
{
    public class AvailabilityService : IAvailabilityService
    {
        private readonly AppDbContext _db;
        private readonly IMapper _mapper;

        public AvailabilityService(AppDbContext db, IMapper mapper)
        {
            _db = db ?? throw new ArgumentNullException(nameof(db));
            _mapper = mapper ?? throw new ArgumentNullException(nameof(mapper));
        }

        public async Task<AvailabilityDto> CreateAsync(AvailabilityCreateDto dto, CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();

            if (dto.End <= dto.Start) throw new ArgumentException("End must be after Start");

            // Professional must exist
            var profExists = await _db.Professionals
                .AsNoTracking()
                .AnyAsync(p => p.Id == dto.ProfessionalId && !p.IsDeleted, cancellationToken);

            if (!profExists) throw new ArgumentException("Professional not found");

            // Check for overlapping availabilities
            var overlap = await HasOverlappingAvailabilityAsync(dto.ProfessionalId, dto.Start, dto.End, null, cancellationToken);
            if (overlap) throw new InvalidOperationException("New availability overlaps existing availability for this professional");

            var entity = new Availability
            {
                ProfessionalId = dto.ProfessionalId,
                StartAt = dto.Start,
                EndAt = dto.End,
                //IsAvailable = dto.IsAvailable,
                CreatedAt = DateTime.UtcNow,
                IsDeleted = false
            };

            _db.Availabilities.Add(entity);
            await _db.SaveChangesAsync(cancellationToken);

            return _mapper.Map<AvailabilityDto>(entity);
        }

        public async Task<AvailabilityDto?> GetAsync(int id, CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();

            var entity = await _db.Availabilities
                .AsNoTracking()
                .FirstOrDefaultAsync(a => a.Id == id && !a.IsDeleted, cancellationToken);

            return entity == null ? null : _mapper.Map<AvailabilityDto>(entity);
        }

        public async Task<List<AvailabilityDto>> ListByProfessionalAsync(Guid professionalId, CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();

            var list = await _db.Availabilities
                .AsNoTracking()
                .Where(a => a.ProfessionalId == professionalId && !a.IsDeleted)
                .OrderBy(a => a.StartAt)
                .ToListAsync(cancellationToken);

            return _mapper.Map<List<AvailabilityDto>>(list);
        }

        public async Task<bool> UpdateAsync(int id, AvailabilityUpdateDto dto, CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();

            var entity = await _db.Availabilities.FirstOrDefaultAsync(a => a.Id == id && !a.IsDeleted, cancellationToken);
            if (entity == null) return false;

            if (dto.End <= dto.Start) throw new ArgumentException("End must be after Start");

            // Check overlap excluding current availability
            var overlap = await HasOverlappingAvailabilityAsync(entity.ProfessionalId, dto.Start, dto.End, id, cancellationToken);
            if (overlap) throw new InvalidOperationException("Updated availability overlaps existing availability for this professional");

            entity.StartAt = dto.Start;
            entity.EndAt = dto.End;
            //entity.IsAvailable = dto.IsAvailable;
            entity.UpdatedAt = DateTime.UtcNow;

            await _db.SaveChangesAsync(cancellationToken);
            return true;
        }

        public async Task<bool> DeleteAsync(int id, CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();

            var entity = await _db.Availabilities.FirstOrDefaultAsync(a => a.Id == id && !a.IsDeleted, cancellationToken);
            if (entity == null) return false;

            // Soft delete
            entity.IsDeleted = true;
            entity.UpdatedAt = DateTime.UtcNow;

            await _db.SaveChangesAsync(cancellationToken);
            return true;
        }

        public async Task<bool> IsSlotAvailableForProfessionalAsync(Guid professionalId, DateTime start, DateTime end, CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();

            if (end <= start) return false;

            // 1) Slot must be covered by at least one availability window marked IsAvailable
            var containsWindow = await _db.Availabilities.AnyAsync(a =>
                a.ProfessionalId == professionalId &&
                !a.IsDeleted &&
                //a.IsAvailable &&
                a.StartAt <= start &&
                a.EndAt >= end, cancellationToken);

            if (!containsWindow) return false;

            // 2) Slot must not conflict with existing Accepted/InProgress bookings for the same professional
            // We'll fetch overlapping bookings within the window, then compute their durations (safer for EF translation)
            var overlappingBookings = await _db.Bookings
                .Where(b =>
                    !b.IsDeleted &&
                    b.ProfessionalId == professionalId &&
                    (b.Status == "Accepted" || b.Status == "InProgress") &&
                    b.ScheduledAt < end &&
                    b.ScheduledAt.AddMinutes(
                        _db.BookingItems.Where(bi => bi.BookingId == b.Id).Sum(bi => (int?)(bi.DurationMinutes ?? 0)) ?? 0
                    ) > start
                )
                .AsNoTracking()
                .ToListAsync(cancellationToken);

            // If EF translation fails for the above Sum subquery in your environment, replace with the fallback below (uncomment):
            /*
            var overlappingBookings = await _db.Bookings
                .Where(b =>
                    !b.IsDeleted &&
                    b.ProfessionalId == professionalId &&
                    (b.Status == "Accepted" || b.Status == "InProgress") &&
                    b.ScheduledAt < end &&
                    b.ScheduledAt >= start.AddHours(-24) // limit scan to recent ones - adjust as needed
                )
                .AsNoTracking()
                .ToListAsync(cancellationToken);

            // compute durations in memory using booking items
            overlappingBookings = overlappingBookings
                .Where(b =>
                {
                    var dur = _db.BookingItems.Where(bi => bi.BookingId == b.Id).Sum(bi => (int?)(bi.DurationMinutes ?? 0)) ?? 0;
                    var bEnd = b.ScheduledAt.AddMinutes(dur > 0 ? dur : 60);
                    return b.ScheduledAt < end && bEnd > start;
                }).ToList();
            */

            return !overlappingBookings.Any();
        }

        public async Task<bool> HasOverlappingAvailabilityAsync(Guid professionalId, DateTime start, DateTime end, int? excludeId = null, CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();

            if (end <= start) return true;

            var q = _db.Availabilities.Where(a =>
                a.ProfessionalId == professionalId &&
                !a.IsDeleted);

            if (excludeId.HasValue) q = q.Where(a => a.Id != excludeId.Value);

            // overlap condition: existing.Start < new.End && existing.End > new.Start  (any overlap)
            var overlapExists = await q.AnyAsync(a => a.StartAt < end && a.EndAt > start, cancellationToken);
            return overlapExists;
        }
    }
}
