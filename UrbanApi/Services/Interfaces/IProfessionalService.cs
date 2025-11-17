using UrbanApi.Dto;

namespace UrbanApi.Services.Interfaces
{
    public interface IProfessionalService
    {
        Task<ProfessionalSummaryDto?> GetProfessionalSummaryAsync(Guid professionalId, int recentCount = 5, CancellationToken cancellationToken = default);
        //Task<ProfessionalSummaryDto?> GetProfessionalSummaryAsync(Guid professionalId, int recentCount = 5, CancellationToken cancellationToken = default);
    }
}
