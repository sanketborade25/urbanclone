using Microsoft.EntityFrameworkCore;
using UrbanApi.Data;
using UrbanApi.Dto;
using UrbanApi.Models;
using UrbanApi.Services.Interfaces;

namespace UrbanApi.Services.Implementations
{
    public class PaymentService : IPaymentService
    {
        private readonly AppDbContext _db;

        public PaymentService(AppDbContext db)
        {
            _db = db ?? throw new ArgumentNullException(nameof(db));
        }

        public async Task<PaymentDto> CreatePaymentAsync(PaymentCreateDto dto, CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();

            // Basic validation
            if (dto.Amount <= 0) throw new ArgumentException("Amount must be > 0");
            // ensure booking exists
            var booking = await _db.Bookings.FirstOrDefaultAsync(b => b.Id == dto.BookingId && !b.IsDeleted, cancellationToken);
            if (booking == null) throw new ArgumentException("Booking not found");

            // Idempotency: if there's already a payment for booking with same providerPaymentId, return it
            if (!string.IsNullOrWhiteSpace(dto.ProviderPaymentId))
            {
                var existing = await _db.Payments.AsNoTracking()
                    .FirstOrDefaultAsync(p => !p.IsDeleted && p.BookingId == dto.BookingId && p.ProviderPaymentId == dto.ProviderPaymentId, cancellationToken);
                if (existing != null)
                {
                    return MapToDto(existing);
                }
            }

            var entity = new Payment
            {
                BookingId = dto.BookingId,
                Provider = dto.Provider ?? "Stub",
                ProviderPaymentId = dto.ProviderPaymentId,
                Amount = dto.Amount,
                Status = "Pending", // initial
                CreatedAt = DateTime.UtcNow,
                IsDeleted = false
            };

            _db.Payments.Add(entity);
            await _db.SaveChangesAsync(cancellationToken);

            return MapToDto(entity);
        }

        public async Task<PaymentDto?> GetByIdAsync(int id, CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var p = await _db.Payments.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id && !x.IsDeleted, cancellationToken);
            return p == null ? null : MapToDto(p);
        }

        public async Task<PaymentDto?> GetByBookingIdAsync(Guid bookingId, CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var p = await _db.Payments.AsNoTracking().FirstOrDefaultAsync(x => x.BookingId == bookingId && !x.IsDeleted, cancellationToken);
            return p == null ? null : MapToDto(p);
        }

        public async Task<bool> UpdateStatusAsync(int id, PaymentStatusUpdateDto dto, CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();

            var p = await _db.Payments.FirstOrDefaultAsync(x => x.Id == id && !x.IsDeleted, cancellationToken);
            if (p == null) return false;

            p.Status = dto.Status;
            if (!string.IsNullOrWhiteSpace(dto.ProviderPaymentId))
                p.ProviderPaymentId = dto.ProviderPaymentId;
            p.UpdatedAt = DateTime.UtcNow;

            await _db.SaveChangesAsync(cancellationToken);

            // If payment moved to Paid, update Booking.PaymentStatus and maybe TotalAmount (BookingService should handle, but we can do simple update)
            if (string.Equals(dto.Status, "Paid", StringComparison.OrdinalIgnoreCase))
            {
                var booking = await _db.Bookings.FirstOrDefaultAsync(b => b.Id == p.BookingId && !b.IsDeleted, cancellationToken);
                if (booking != null)
                {
                    booking.PaymentStatus = "Paid";
                    booking.UpdatedAt = DateTime.UtcNow;
                    await _db.SaveChangesAsync(cancellationToken);
                }
            }

            return true;
        }

        public async Task<RefundResultDto> RefundAsync(int id, RefundRequestDto dto, CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();

            var p = await _db.Payments.FirstOrDefaultAsync(x => x.Id == id && !x.IsDeleted, cancellationToken);
            if (p == null) return new RefundResultDto { Success = false, Error = "Payment not found" };

            if (dto.Amount <= 0 || dto.Amount > p.Amount)
                return new RefundResultDto { Success = false, Error = "Invalid refund amount" };

            // STUB: simulate refund success and change status to Refunded
            p.Status = "Refunded";
            p.UpdatedAt = DateTime.UtcNow;
            await _db.SaveChangesAsync(cancellationToken);

            // In real gateway, call provider API and save ProviderRefundId
            return new RefundResultDto { Success = true, ProviderRefundId = $"stub-refund-{Guid.NewGuid():N}" };
        }

        public async Task<bool> VerifyPaymentAsync(int id, CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();

            var p = await _db.Payments.FirstOrDefaultAsync(x => x.Id == id && !x.IsDeleted, cancellationToken);
            if (p == null) return false;

            // STUB: In real integration, call provider's verify endpoint (signature check, status)
            // For stub: mark Paid if ProviderPaymentId present and status is Pending
            if (string.Equals(p.Status, "Pending", StringComparison.OrdinalIgnoreCase) && !string.IsNullOrWhiteSpace(p.ProviderPaymentId))
            {
                p.Status = "Paid";
                p.UpdatedAt = DateTime.UtcNow;
                await _db.SaveChangesAsync(cancellationToken);

                // update associated booking payment status as well
                var booking = await _db.Bookings.FirstOrDefaultAsync(b => b.Id == p.BookingId && !b.IsDeleted, cancellationToken);
                if (booking != null)
                {
                    booking.PaymentStatus = "Paid";
                    booking.UpdatedAt = DateTime.UtcNow;
                    await _db.SaveChangesAsync(cancellationToken);
                }

                return true;
            }

            return false;
        }

        private static PaymentDto MapToDto(Payment p) => new PaymentDto
        {
            Id = p.Id,
            BookingId = p.BookingId,
            Provider = p.Provider,
            ProviderPaymentId = p.ProviderPaymentId,
            Amount = p.Amount,
            Status = p.Status,
            CreatedAt = p.CreatedAt,
            UpdatedAt = p.UpdatedAt
        };
    }
}
