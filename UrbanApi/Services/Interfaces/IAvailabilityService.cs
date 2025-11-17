using UrbanApi.Dto;

namespace UrbanApi.Services.Interfaces
{
    public interface IAvailabilityService
    {
        Task<AvailabilityDto> CreateAsync(AvailabilityCreateDto dto, CancellationToken cancellationToken = default);
        Task<AvailabilityDto?> GetAsync(int id, CancellationToken cancellationToken = default);
        Task<List<AvailabilityDto>> ListByProfessionalAsync(Guid professionalId, CancellationToken cancellationToken = default);
        Task<bool> UpdateAsync(int id, AvailabilityUpdateDto dto, CancellationToken cancellationToken = default);
        Task<bool> DeleteAsync(int id, CancellationToken cancellationToken = default);
        Task<bool> IsSlotAvailableForProfessionalAsync(Guid professionalId, DateTime start, DateTime end, CancellationToken cancellationToken = default);
        /// <summary>Checks if the given availability overlaps any existing availability for the professional (excluding optional excludeId).</summary>
        Task<bool> HasOverlappingAvailabilityAsync(Guid professionalId, DateTime start, DateTime end, int? excludeId = null, CancellationToken cancellationToken = default);
    }
}
