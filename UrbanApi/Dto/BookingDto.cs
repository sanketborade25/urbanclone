using System;
using System.Collections.Generic;

namespace UrbanApi.Dto
{
    public class BookingDto
    {
        public Guid Id { get; set; }
        public Guid UserId { get; set; }
        public Guid? ProfessionalId { get; set; }
        public string BookingReference { get; set; } = string.Empty;
        public string Status { get; set; } = string.Empty;
        public DateTime ScheduledAt { get; set; }
        public decimal TotalAmount { get; set; }
        public string PaymentStatus { get; set; } = string.Empty;
        public List<BookingItemDetailDto> Items { get; set; } = new();
    }

    public class BookingCreateDto
    {
        public Guid UserId { get; set; }
        public int? AddressId { get; set; }
        public DateTime ScheduledAt { get; set; }
        public List<BookingItemDetailDto> Items { get; set; } = new();
        public string? Notes { get; set; }
    }
}
