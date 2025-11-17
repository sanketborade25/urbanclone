using UrbanApi.Models;
using static Microsoft.EntityFrameworkCore.DbLoggerCategory;

namespace UrbanApi.Dto
{
    public class ServiceDto
    {
        public int Id { get; set; }
        public int CategoryId { get; set; }
        public int? CityId { get; set; }
        public string Title { get; set; } = null!;
        public string? ShortDescription { get; set; }
        public decimal BasePrice { get; set; }
        public int? DurationMinutes { get; set; }
        public bool IsActive { get; set; }

        // Optional inline options (populated only when includeOptions = true)
        public List<ServiceOptionDto>? Options { get; set; }
    }
    // Service create/update DTOs used by admin CRUD endpoints
    public class ServiceCreateDto
    {
        public int CategoryId { get; set; }
        public int? CityId { get; set; }
        public string Title { get; set; } = string.Empty;
        public string? ShortDescription { get; set; }
        public string? LongDescription { get; set; }
        public decimal BasePrice { get; set; }
        public int? DurationMinutes { get; set; }
        public bool IsActive { get; set; } = true;

        // Option list (optional). Each option here does NOT include ServiceId (it will be set by server).
        public List<ServiceOptionForCreateDto> Options { get; set; } = new();
    }

    public class ServiceUpdateDto
    {
        public int CategoryId { get; set; }
        public int? CityId { get; set; }
        public string Title { get; set; } = string.Empty;
        public string? ShortDescription { get; set; }
        public string? LongDescription { get; set; }
        public decimal BasePrice { get; set; }
        public int? DurationMinutes { get; set; }
        public bool IsActive { get; set; } = true;

        // Full replacement list for options (server will sync)
        public List<ServiceOptionForCreateDto> Options { get; set; } = new();
    }

    public class ServiceOptionForCreateDto
    {
        public string? Name { get; set; }
        public decimal Price { get; set; }
        public int? DurationMinutes { get; set; }
    }
}
