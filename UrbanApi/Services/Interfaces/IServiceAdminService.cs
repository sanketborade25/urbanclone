using UrbanApi.Dto;

namespace UrbanApi.Services.Interfaces
{
    public interface IServiceAdminService
    {
        Task<ServiceDetailDto> CreateAsync(ServiceCreateDto dto, CancellationToken cancellationToken = default);
        Task<ServiceDetailDto?> GetByIdAsync(int id, CancellationToken cancellationToken = default);
        Task<List<ServiceListItemDto>> GetAllAsync(CancellationToken cancellationToken = default);
        Task<bool> UpdateAsync(int id, ServiceUpdateDto dto, CancellationToken cancellationToken = default);
        Task<bool> DeleteAsync(int id, CancellationToken cancellationToken = default); // soft-delete
    }
}
