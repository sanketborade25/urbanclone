using UrbanApi.Dto;

namespace UrbanApi.Services.Interfaces
{
    public interface IReviewService
    {
        Task<ReviewDto> CreateAsync(ReviewCreateDto dto, CancellationToken cancellationToken = default);
        Task<ReviewDto?> GetByIdAsync(int id, CancellationToken cancellationToken = default);
        Task<List<ReviewDto>> GetByProfessionalAsync(Guid professionalId, int page = 1, int pageSize = 20, CancellationToken cancellationToken = default);
        Task<List<ReviewDto>> GetByUserAsync(Guid userId, int page = 1, int pageSize = 20, CancellationToken cancellationToken = default);
        Task<bool> UpdateAsync(int id, ReviewUpdateDto dto, CancellationToken cancellationToken = default);
        Task<bool> DeleteAsync(int id, CancellationToken cancellationToken = default);
    }
}
