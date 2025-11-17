namespace UrbanApi.Dto
{
    public class ServiceOptionDto
    {
        public int Id { get; set; }
        public int ServiceId { get; set; }
        public string? Name { get; set; }
        public decimal Price { get; set; }
        public int? DurationMinutes { get; set; }
    }

    public class ServiceOptionCreateDto
    {
        public int ServiceId { get; set; }
        public string? Name { get; set; }
        public decimal Price { get; set; }
        public int? DurationMinutes { get; set; }
    }
    // Item returned in list queries
    public class ServiceListItemDto
    {
        public int Id { get; set; }
        public int CategoryId { get; set; }
        public int? CityId { get; set; }
        public string Title { get; set; } = string.Empty;
        public string? ShortDescription { get; set; }
        public decimal BasePrice { get; set; }
        public int? DurationMinutes { get; set; }
        public bool IsActive { get; set; }
        // Optional: enriched fields populated when requested
        public string? CategoryName { get; set; }
        public string? CityName { get; set; }
        public int? ProfessionalCount { get; set; } // number of professionals in service.CityId (assumption)

        public List<ServiceOptionDto> Options { get; set; } = [];
    }

    // Detailed service with included options and category/city basic info
    public class ServiceDetailDto
    {
        public int Id { get; set; }
        public int CategoryId { get; set; }
        public int? CityId { get; set; }
        public string Title { get; set; } = string.Empty;
        public string? ShortDescription { get; set; }
        public string? LongDescription { get; set; }
        public decimal BasePrice { get; set; }
        public int? DurationMinutes { get; set; }
        public bool IsActive { get; set; }

        // navigation-friendly fields
        public string? CategoryName { get; set; }
        public string? CityName { get; set; }

        public List<ServiceOptionDto> Options { get; set; } = new();
    }

    // Generic paged result for list endpoints
    public class PagedResult<T>
    {
        public int Page { get; set; }
        public int PageSize { get; set; }
        public long Total { get; set; }
        public List<T> Items { get; set; } = new();
    }
}
