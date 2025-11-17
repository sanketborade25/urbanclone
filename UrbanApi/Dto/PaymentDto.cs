using System;

namespace UrbanApi.Dto
{
    //public class PaymentDto
    //{
    //    public int Id { get; set; }
    //    public Guid BookingId { get; set; }
    //    public string? Provider { get; set; }
    //    public string? ProviderPaymentId { get; set; }
    //    public decimal Amount { get; set; }
    //    public string? Status { get; set; }
    //}

    public class PaymentCreateDto
    {
        public Guid BookingId { get; set; }
        public string? Provider { get; set; }
        public string? ProviderPaymentId { get; set; }
        public decimal Amount { get; set; }
        public string? Status { get; set; } // "Paid" / "Pending" etc.
    }


    public class PaymentDto
    {
        public int Id { get; set; }
        public Guid BookingId { get; set; }
        public string? Provider { get; set; }
        public string? ProviderPaymentId { get; set; }
        public decimal Amount { get; set; }
        public string? Status { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime? UpdatedAt { get; set; }
    }

    public class PaymentStatusUpdateDto
    {
        public string Status { get; set; } = string.Empty; // e.g., Pending, Paid, Failed, Refunded
        public string? ProviderPaymentId { get; set; }     // set/update provider id if available
    }

    public class RefundRequestDto
    {
        public decimal Amount { get; set; } // amount to refund (<= payment amount)
        public string? Reason { get; set; }
    }

    public class RefundResultDto
    {
        public bool Success { get; set; }
        public string? ProviderRefundId { get; set; }
        public string? Error { get; set; }
    }
}
