using UrbanApi.Dto;

namespace UrbanApi.Services.Interfaces
{
    public interface IBookingService
    {
        Task<BookingDto> CreateBookingAsync(BookingCreateDto dto, CancellationToken cancellationToken = default);
        Task<BookingDto?> GetBookingAsync(Guid bookingId, CancellationToken cancellationToken = default);
        Task<List<BookingDto>> ListBookingsAsync(int page = 1, int pageSize = 20, CancellationToken cancellationToken = default);
        Task<bool> AssignProfessionalAsync(Guid bookingId, AssignProfessionalDto dto, CancellationToken cancellationToken = default);
        Task<bool> UpdateStatusAsync(Guid bookingId, UpdateStatusDto dto, CancellationToken cancellationToken = default);
        Task<PaymentDto> CreatePaymentStubAsync(PaymentCreateDto dto, CancellationToken cancellationToken = default);
        Task<List<ProfessionalDto>> FindMatchingProfessionalsAsync(Guid bookingId, int max = 10, CancellationToken cancellationToken = default);
    }
}
