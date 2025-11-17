using UrbanApi.Dto;

namespace UrbanApi.Services.Interfaces
{
    public interface ICouponService
    {
        Task<CouponApplyResultDto> ValidateAndCalculateAsync(CouponApplyDto dto, CancellationToken cancellationToken = default);

        // Admin operations
        Task<Dto.CouponDto> CreateAsync(CouponCreateDto dto, CancellationToken cancellationToken = default);
        Task<Dto.CouponDto?> GetByIdAsync(int id, CancellationToken cancellationToken = default);
        Task<Dto.CouponDto?> GetByCodeAsync(string code, CancellationToken cancellationToken = default);
        Task<bool> UpdateAsync(int id, CouponUpdateDto dto, CancellationToken cancellationToken = default);
        Task<bool> DeleteAsync(int id, CancellationToken cancellationToken = default); // soft-delete
    }
}
