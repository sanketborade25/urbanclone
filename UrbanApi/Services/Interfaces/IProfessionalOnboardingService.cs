using UrbanApi.Dto;

namespace UrbanApi.Services.Interfaces
{
    public interface IProfessionalOnboardingService
    {
        Task<ProfessionalDto> RegisterProfessionalAsync(ProfessionalRegisterDto dto, CancellationToken cancellationToken = default);
        Task<DocumentUploadResultDto> UploadDocumentAsync(Guid professionalId, IFormFile file, string documentType, CancellationToken cancellationToken = default);
        Task<List<DocumentUploadResultDto>> ListDocumentsForProfessionalAsync(Guid professionalId, CancellationToken cancellationToken = default);
        Task<FileStream?> DownloadDocumentStreamAsync(int documentId, CancellationToken cancellationToken = default);
        Task<bool> ApproveDocumentAsync(int documentId, DocumentApproveDto dto, CancellationToken cancellationToken = default);
        Task<bool> RejectDocumentAsync(int documentId, string? reason, CancellationToken cancellationToken = default);
    }
}
