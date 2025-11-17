using System;

namespace UrbanApi.Dto
{
    public class CouponDto
    {
        public int Id { get; set; }
        //public string Code { get; set; } = null!;
        //public decimal DiscountAmount { get; set; }
        //public decimal? DiscountPercentage { get; set; }
        //public bool IsActive { get; set; }
        public string Code { get; set; } = string.Empty;
        public decimal? DiscountAmount { get; set; } // fixed amount
        public decimal? DiscountPercentage { get; set; } // 0-100
        public DateTime? ValidFrom { get; set; }
        public DateTime? ValidTo { get; set; }
        public bool IsActive { get; set; } = true;
    }

    //public class CouponCreateDto
    //{
    //    public string Code { get; set; } = null!;
    //    public decimal DiscountAmount { get; set; }
    //    public decimal? DiscountPercentage { get; set; }
    //    public DateTime? ValidFrom { get; set; }
    //    public DateTime? ValidTo { get; set; }
    //}
    // Request from client to validate/apply a coupon (bookingId optional)
    public class CouponApplyDto
    {
        public string Code { get; set; } = string.Empty;
        public decimal CartAmount { get; set; } // total before discount
        public Guid? BookingId { get; set; }    // optional: to ensure one coupon per booking or validate booking existence
        public Guid? UserId { get; set; }       // optional: to check user-specific rules (not implemented now)
    }

    // Result returned to client when applying coupon
    public class CouponApplyResultDto
    {
        public bool Success { get; set; }
        public string? Error { get; set; }
        public string Code { get; set; } = string.Empty;
        public decimal OriginalAmount { get; set; }
        public decimal DiscountAmount { get; set; }
        public decimal FinalAmount { get; set; }
        public int? CouponId { get; set; }
    }

    // Admin create/update DTOs (if you prefer typed DTOs for admin endpoints)
    public class CouponCreateDto
    {
        public string Code { get; set; } = string.Empty;
        public decimal? DiscountAmount { get; set; } // fixed amount
        public decimal? DiscountPercentage { get; set; } // 0-100
        public DateTime? ValidFrom { get; set; }
        public DateTime? ValidTo { get; set; }
        public bool IsActive { get; set; } = true;
    }

    public class CouponUpdateDto : CouponCreateDto { }
}
