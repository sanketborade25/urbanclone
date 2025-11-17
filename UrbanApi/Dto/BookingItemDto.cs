using System;
using System.Diagnostics.Contracts;

namespace UrbanApi.Dto
{
    public class BookingItemDto
    {
        public int Id { get; set; }
        public Guid BookingId { get; set; }
        public int ServiceId { get; set; }
        public int? ServiceOptionId { get; set; }
        public decimal Price { get; set; }
        public int? DurationMinutes { get; set; }
        //public int? Quantity { get; set; }
    }

    public class BookingItemCreateDto
    {
        public int ServiceId { get; set; }
        public int? ServiceOptionId { get; set; }
        public int Quantity { get; set; } = 1;
    }
    public class BookingItemDetailDto
    {
        public int Id { get; set; }
        public int ServiceId { get; set; }
        public int? ServiceOptionId { get; set; }
        public string? ServiceTitle { get; set; }
        public string? OptionName { get; set; }
        public decimal Price { get; set; }
        public int DurationMinutes { get; set; }
        public int Quantity { get; set; }
    }
}
