using UrbanApi.Dto;

namespace UrbanApi.Services.Interfaces
{
    public interface IPaymentService
    {
        Task<PaymentDto> CreatePaymentAsync(PaymentCreateDto dto, CancellationToken cancellationToken = default);
        Task<PaymentDto?> GetByIdAsync(int id, CancellationToken cancellationToken = default);
        Task<PaymentDto?> GetByBookingIdAsync(Guid bookingId, CancellationToken cancellationToken = default);
        Task<bool> UpdateStatusAsync(int id, PaymentStatusUpdateDto dto, CancellationToken cancellationToken = default);
        Task<RefundResultDto> RefundAsync(int id, RefundRequestDto dto, CancellationToken cancellationToken = default);

        // Gateway hooks (stubs) - later implementation can call gateway SDKs
        Task<bool> VerifyPaymentAsync(int id, CancellationToken cancellationToken = default);
    }
}
