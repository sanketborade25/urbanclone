using UrbanApi.Dto;

namespace UrbanApi.Services.Interfaces
{
    public interface IServiceService
    {
        Task<PagedResult<ServiceListItemDto>> SearchAsync(int? cityId = null, int? categoryId = null, string? q = null, bool? isActive = null, int page = 1, int pageSize = 20, CancellationToken cancellationToken = default);
        Task<ServiceDetailDto?> GetByIdAsync(int id, CancellationToken cancellationToken = default);
        Task<PagedResult<ServiceListItemDto>> GetByCategoryAsync(int categoryId, int page = 1, int pageSize = 20, CancellationToken cancellationToken = default);
    }
}
