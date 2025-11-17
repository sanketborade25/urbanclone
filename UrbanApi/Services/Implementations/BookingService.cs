using AutoMapper;
using Microsoft.EntityFrameworkCore;
using System.Reflection.Metadata.Ecma335;
using UrbanApi.Data;
using UrbanApi.Dto;
using UrbanApi.Models;
using UrbanApi.Services.Interfaces;

namespace UrbanApi.Services.Implementations
{
    public class BookingService : IBookingService
    {
        private readonly AppDbContext _db;
        private readonly IMapper _mapper;
        private readonly IAvailabilityService _availabilityService;

        public BookingService(AppDbContext db, IMapper mapper, IAvailabilityService availabilityService)
        {
            _db = db ?? throw new ArgumentNullException(nameof(db));
            _mapper = mapper ?? throw new ArgumentNullException(nameof(mapper));
            _availabilityService = availabilityService ?? throw new ArgumentNullException(nameof(availabilityService));
        }

        public async Task<BookingDto> CreateBookingAsync(BookingCreateDto dto, CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();

            var user = await _db.Users.FindAsync(new object[] { dto.UserId }, cancellationToken);
            if (user == null) throw new ArgumentException("User not found");

            var booking = new Booking
            {
                Id = Guid.NewGuid(),
                UserId = dto.UserId,
                BookingReference = $"UC-{DateTime.UtcNow:yyyyMMddHHmmss}-{Guid.NewGuid().ToString().Substring(0, 6)}",
                Status = "Pending",
                ScheduledAt = dto.ScheduledAt,
                CreatedAt = DateTime.UtcNow,
                AddressId = dto.AddressId,
                PaymentStatus = "Pending",
                IsDeleted = false
            };

            var items = new List<BookingItem>();
            decimal total = 0m;

            foreach (var it in dto.Items)
            {
                cancellationToken.ThrowIfCancellationRequested();

                var service = await _db.Services
                    .Include(s => s.Options)
                    .FirstOrDefaultAsync(s => s.Id == it.ServiceId && !s.IsDeleted, cancellationToken);

                if (service == null) throw new ArgumentException($"Service {it.ServiceId} not found");

                decimal price = service.BasePrice;
                int? duration = service.DurationMinutes;

                if (it.ServiceOptionId.HasValue)
                {
                    var option = service.Options.FirstOrDefault(o => o.Id == it.ServiceOptionId.Value && !o.IsDeleted);
                    if (option == null) throw new ArgumentException($"Service option {it.ServiceOptionId} not found");
                    price = option.Price;
                    duration = option.DurationMinutes ?? duration;
                }

                var qty = it.Quantity <= 0 ? 1 : it.Quantity;
                total += price * qty;

                items.Add(new BookingItem
                {
                    BookingId = booking.Id,
                    ServiceId = it.ServiceId,
                    ServiceOptionId = it.ServiceOptionId,
                    Price = price,
                    DurationMinutes = duration,
                    //Quantity = qty,
                    CreatedAt = DateTime.UtcNow,
                    IsDeleted = false
                });
            }

            booking.TotalAmount = total;

            await using var tx = await _db.Database.BeginTransactionAsync(cancellationToken);
            try
            {
                _db.Bookings.Add(booking);
                if (items.Any()) _db.BookingItems.AddRange(items);
                await _db.SaveChangesAsync(cancellationToken);

                // Auto-assign best professional (non-blocking if none)
                await TryAutoAssignProfessionalAsync(booking, cancellationToken);

                await tx.CommitAsync(cancellationToken);

                var result = await GetBookingAsync(booking.Id, cancellationToken);
                if (result == null) throw new Exception("Failed to read booking after create");
                return result;
            }
            catch
            {
                try { await tx.RollbackAsync(cancellationToken); } catch { /* swallow rollback exceptions */ }
                throw;
            }
        }

        public async Task<BookingDto?> GetBookingAsync(Guid bookingId, CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();

            var booking = await _db.Bookings
                .Include(b => b.Items)
                    .ThenInclude(bi => bi.Service)
                .Include(b => b.Items)
                    .ThenInclude(bi => bi.ServiceOption)
                .Include(b => b.User)
                .Include(b => b.Professional)
                .Include(b => b.Address)
                .AsNoTracking()
                .FirstOrDefaultAsync(b => b.Id == bookingId && !b.IsDeleted, cancellationToken);

            if (booking == null) return null;

            var dto = _mapper.Map<BookingDto>(booking);

            dto.Items = booking.Items.Select(bi => new BookingItemDetailDto
            {
                Id = bi.Id,
                ServiceId = bi.ServiceId,
                ServiceOptionId = bi.ServiceOptionId,
                ServiceTitle = bi.Service?.Title,
                OptionName = bi.ServiceOption?.Name,
                Price = bi.Price,
                DurationMinutes = bi.DurationMinutes ?? 0,
                //Quantity = bi.Quantity
            }).ToList();

            return dto;
        }

        public async Task<List<BookingDto>> ListBookingsAsync(int page = 1, int pageSize = 20, CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();

            var q = _db.Bookings
                .Include(b => b.Items)
                .AsNoTracking()
                .Where(b => !b.IsDeleted)
                .OrderByDescending(b => b.CreatedAt);

            var bookings = await q.Skip((page - 1) * pageSize).Take(pageSize).ToListAsync(cancellationToken);
            return _mapper.Map<List<BookingDto>>(bookings);
        }

        public async Task<bool> AssignProfessionalAsync(Guid bookingId, AssignProfessionalDto dto, CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();

            var booking = await _db.Bookings.FirstOrDefaultAsync(b => b.Id == bookingId && !b.IsDeleted, cancellationToken);
            if (booking == null) return false;

            var professional = await _db.Professionals
                .Include(p => p.Availabilities)
                .FirstOrDefaultAsync(p => p.Id == dto.ProfessionalId && !p.IsDeleted, cancellationToken);

            if (professional == null) return false;

            if (!await IsProfessionalAvailableForBookingAsync(professional, booking, cancellationToken)) return false;

            booking.ProfessionalId = professional.Id;
            booking.Status = "Accepted";
            booking.UpdatedAt = DateTime.UtcNow;

            await _db.SaveChangesAsync(cancellationToken);
            return true;
        }

        public async Task<bool> UpdateStatusAsync(Guid bookingId, UpdateStatusDto dto, CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();

            var booking = await _db.Bookings.FirstOrDefaultAsync(b => b.Id == bookingId && !b.IsDeleted, cancellationToken);
            if (booking == null) return false;

            var allowed = new Dictionary<string, string[]>
            {
                ["Pending"] = new[] { "Accepted", "Cancelled" },
                ["Accepted"] = new[] { "InProgress", "Cancelled" },
                ["InProgress"] = new[] { "Completed", "Cancelled" },
                ["Completed"] = Array.Empty<string>(),
                ["Cancelled"] = Array.Empty<string>()
            };

            var current = booking.Status ?? "Pending";
            if (!allowed.ContainsKey(current) || !allowed[current].Contains(dto.Status))
            {
                throw new InvalidOperationException($"Invalid status transition {current} -> {dto.Status}");
            }

            booking.Status = dto.Status;
            booking.UpdatedAt = DateTime.UtcNow;
            await _db.SaveChangesAsync(cancellationToken);
            return true;
        }

        public async Task<PaymentDto> CreatePaymentStubAsync(PaymentCreateDto dto, CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();

            var booking = await _db.Bookings.FirstOrDefaultAsync(b => b.Id == dto.BookingId && !b.IsDeleted, cancellationToken);
            if (booking == null) throw new ArgumentException("Booking not found");

            var payment = new Payment
            {
                BookingId = dto.BookingId,
                Provider = dto.Provider,
                ProviderPaymentId = dto.ProviderPaymentId,
                Amount = dto.Amount,
                Status = dto.Status ?? "Paid",
                CreatedAt = DateTime.UtcNow,
                IsDeleted = false
            };

            _db.Payments.Add(payment);

            booking.PaymentStatus = payment.Status == "Paid" ? "Paid" : "Pending";
            booking.UpdatedAt = DateTime.UtcNow;

            await _db.SaveChangesAsync(cancellationToken);

            return _mapper.Map<PaymentDto>(payment);
        }

        public async Task<List<ProfessionalDto>> FindMatchingProfessionalsAsync(Guid bookingId, int max = 10, CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();

            var booking = await _db.Bookings
                .Include(b => b.Items)
                .FirstOrDefaultAsync(b => b.Id == bookingId && !b.IsDeleted, cancellationToken);

            if (booking == null) return new();

            int? cityId = null;
            if (booking.AddressId.HasValue)
            {
                var addr = await _db.Addresses.FindAsync(new object[] { booking.AddressId.Value }, cancellationToken);
                cityId = addr?.CityId;
            }

            var prosQuery = _db.Professionals
                .Include(p => p.Availabilities)
                .Where(p => !p.IsDeleted);

            if (cityId.HasValue)
                prosQuery = prosQuery.Where(p => p.CityId == cityId.Value);

            var pros = await prosQuery
                .OrderByDescending(p => p.Rating)
                .ThenByDescending(p => p.IsVerified)
                .Take(max * 3)
                .ToListAsync(cancellationToken);

            var matched = new List<Professional>();
            foreach (var p in pros)
            {
                cancellationToken.ThrowIfCancellationRequested();

                var available = await IsProfessionalAvailableForBookingAsync(p, booking, cancellationToken);
                if (available) matched.Add(p);
                if (matched.Count >= max) break;
            }

            return _mapper.Map<List<ProfessionalDto>>(matched);
        }

        // -------------------
        // Helpers
        // -------------------

        private async Task TryAutoAssignProfessionalAsync(Booking booking, CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();

            var candidates = await FindMatchingProfessionalsAsync(booking.Id, 5, cancellationToken);
            if (candidates.Any())
            {
                booking.ProfessionalId = candidates.First().Id;
                // keep status Pending — professional should accept
                booking.UpdatedAt = DateTime.UtcNow;
                await _db.SaveChangesAsync(cancellationToken);
            }
        }

        private async Task<bool> IsProfessionalAvailableForBookingAsync(Professional prof, Booking booking, CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();

            // Ensure booking items are loaded (duration calc)
            if (booking.Items == null || !booking.Items.Any())
            {
                var items = await _db.BookingItems.Where(bi => bi.BookingId == booking.Id).ToListAsync(cancellationToken);
                booking.Items = items;
            }

            var durationMinutes = booking.Items?.Sum(i => i.DurationMinutes ?? 0) ?? 0;
            if (durationMinutes <= 0) durationMinutes = 60;
            var start = booking.ScheduledAt;
            var end = start.AddMinutes(durationMinutes);

            // Delegate availability + conflict checks to AvailabilityService
            var isAvailable = await _availabilityService.IsSlotAvailableForProfessionalAsync(prof.Id, start, end, cancellationToken);
            return isAvailable;
        }
    }
}
