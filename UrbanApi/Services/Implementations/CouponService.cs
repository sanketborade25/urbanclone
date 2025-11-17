using Microsoft.EntityFrameworkCore;
using UrbanApi.Data;
using UrbanApi.Dto;
using UrbanApi.Services.Interfaces;

namespace UrbanApi.Services.Implementations
{
    public class CouponService : ICouponService
    {
        private readonly AppDbContext _db;

        public CouponService(AppDbContext db)
        {
            _db = db ?? throw new ArgumentNullException(nameof(db));
        }

        /// <summary>
        /// Validates coupon code and calculates discount amount for the provided cart amount.
        /// Does NOT mutate booking or create payment rows — returns calculation only.
        /// </summary>
        public async Task<CouponApplyResultDto> ValidateAndCalculateAsync(CouponApplyDto dto, CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();

            var result = new CouponApplyResultDto
            {
                Success = false,
                Code = dto.Code ?? string.Empty,
                OriginalAmount = dto.CartAmount,
                DiscountAmount = 0m,
                FinalAmount = dto.CartAmount,
                CouponId = null
            };

            if (string.IsNullOrWhiteSpace(dto.Code))
            {
                result.Error = "Coupon code required";
                return result;
            }

            var now = DateTime.UtcNow;

            var coupon = await _db.Coupons
                .AsNoTracking()
                .Where(c => !c.IsDeleted && c.Code.ToLower() == dto.Code.Trim().ToLower())
                .FirstOrDefaultAsync(cancellationToken);

            if (coupon == null)
            {
                result.Error = "Coupon not found";
                return result;
            }

            // Check active flag
            if (!coupon.IsActive)
            {
                result.Error = "Coupon is not active";
                return result;
            }

            // Check validity window
            if (coupon.ValidFrom.HasValue && coupon.ValidFrom.Value > now)
            {
                result.Error = $"Coupon becomes valid from {coupon.ValidFrom.Value:yyyy-MM-dd}";
                return result;
            }

            if (coupon.ValidTo.HasValue && coupon.ValidTo.Value < now)
            {
                result.Error = "Coupon has expired";
                return result;
            }

            // Optional: check booking already used coupon (not in schema) - skip or implement if Booking has CouponId property
            if (dto.BookingId.HasValue)
            {
                // If your booking model had a CouponId you could detect reuse:
                var booking = await _db.Bookings
                    .AsNoTracking()
                    .FirstOrDefaultAsync(b => b.Id == dto.BookingId.Value && !b.IsDeleted, cancellationToken);

                if (booking == null)
                {
                    result.Error = "Booking not found";
                    return result;
                }

                // if booking already has coupon (field Booking.CouponCode or CouponId) you should disallow.
                // Example (uncomment if you have Booking.CouponCode / Booking.CouponId):
                // if (!string.IsNullOrWhiteSpace(booking.CouponCode)) { result.Error = "Coupon already applied to booking"; return result; }
            }

            // Now calculate discount
            decimal discount = 0m;
            if ( !String.IsNullOrEmpty(coupon.DiscountAmount.ToString() ) && coupon.DiscountAmount > 0)
            {
                discount = coupon.DiscountAmount;
            }
            else if (coupon.DiscountPercentage.HasValue && coupon.DiscountPercentage.Value > 0)
            {
                var percent = coupon.DiscountPercentage.Value;
                discount = Math.Round(dto.CartAmount * (percent / 100m), 2); // round to 2 decimals
            }
            else
            {
                result.Error = "Coupon is not configured with discount value";
                return result;
            }

            // Cap discount to cart amount (don't produce negative totals)
            if (discount > dto.CartAmount) discount = dto.CartAmount;

            // Build result
            result.Success = true;
            result.CouponId = coupon.Id;
            result.DiscountAmount = discount;
            result.FinalAmount = Math.Round(dto.CartAmount - discount, 2);

            return result;
        }

        // ----------------
        // Admin CRUD
        // ----------------

        public async Task<Dto.CouponDto> CreateAsync(CouponCreateDto dto, CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();

            // validate code uniqueness
            var exists = await _db.Coupons.AnyAsync(c => !c.IsDeleted && c.Code.ToLower() == dto.Code.Trim().ToLower(), cancellationToken);
            if (exists) throw new ArgumentException("Coupon code already exists");

            var entity = new Models.Coupon
            {
                Code = dto.Code.Trim(),
                DiscountAmount = (decimal)dto.DiscountAmount!,
                DiscountPercentage = dto.DiscountPercentage,
                ValidFrom = dto.ValidFrom,
                ValidTo = dto.ValidTo,
                IsActive = dto.IsActive,
                CreatedAt = DateTime.UtcNow,
                IsDeleted = false
            };

            _db.Coupons.Add(entity);
            await _db.SaveChangesAsync(cancellationToken);

            // Map to your existing CouponDto shape manually (or use AutoMapper if you prefer)
            return new Dto.CouponDto
            {
                Id = entity.Id,
                Code = entity.Code,
                DiscountAmount = entity.DiscountAmount,
                DiscountPercentage = entity.DiscountPercentage,
                ValidFrom = entity.ValidFrom,
                ValidTo = entity.ValidTo,
                IsActive = entity.IsActive
            };
        }

        public async Task<Dto.CouponDto?> GetByIdAsync(int id, CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var c = await _db.Coupons.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id && !x.IsDeleted, cancellationToken);
            if (c == null) return null;
            return new Dto.CouponDto
            {
                Id = c.Id,
                Code = c.Code,
                DiscountAmount = c.DiscountAmount,
                DiscountPercentage = c.DiscountPercentage,
                ValidFrom = c.ValidFrom,
                ValidTo = c.ValidTo,
                IsActive = c.IsActive
            };
        }

        public async Task<Dto.CouponDto?> GetByCodeAsync(string code, CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var c = await _db.Coupons.AsNoTracking().FirstOrDefaultAsync(x => !x.IsDeleted && x.Code.ToLower() == code.Trim().ToLower(), cancellationToken);
            if (c == null) return null;
            return new Dto.CouponDto
            {
                Id = c.Id,
                Code = c.Code,
                DiscountAmount = c.DiscountAmount,
                DiscountPercentage = c.DiscountPercentage,
                ValidFrom = c.ValidFrom,
                ValidTo = c.ValidTo,
                IsActive = c.IsActive
            };
        }

        public async Task<bool> UpdateAsync(int id, CouponUpdateDto dto, CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var c = await _db.Coupons.FirstOrDefaultAsync(x => x.Id == id && !x.IsDeleted, cancellationToken);
            if (c == null) return false;

            // if code changed, ensure uniqueness
            if (!string.Equals(c.Code, dto.Code?.Trim(), StringComparison.OrdinalIgnoreCase))
            {
                var exists = await _db.Coupons.AnyAsync(x => !x.IsDeleted && x.Id != id && x.Code.ToLower() == dto.Code!.Trim().ToLower(), cancellationToken);
                if (exists) throw new ArgumentException("Coupon code already exists");
            }

            c.Code = dto.Code!.Trim();
            c.DiscountAmount = (decimal)dto.DiscountAmount!;
            c.DiscountPercentage = dto.DiscountPercentage;
            c.ValidFrom = dto.ValidFrom;
            c.ValidTo = dto.ValidTo;
            c.IsActive = dto.IsActive;
            c.UpdatedAt = DateTime.UtcNow;

            await _db.SaveChangesAsync(cancellationToken);
            return true;
        }

        public async Task<bool> DeleteAsync(int id, CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var c = await _db.Coupons.FirstOrDefaultAsync(x => x.Id == id && !x.IsDeleted, cancellationToken);
            if (c == null) return false;
            c.IsDeleted = true;
            c.UpdatedAt = DateTime.UtcNow;
            await _db.SaveChangesAsync(cancellationToken);
            return true;
        }
    }
}
