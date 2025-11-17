using AutoMapper;
using Microsoft.EntityFrameworkCore;
using UrbanApi.Data;
using UrbanApi.Dto;
using UrbanApi.Models;
using UrbanApi.Services.Interfaces;

namespace UrbanApi.Services.Implementations
{
    public class ProfessionalOnboardingService : IProfessionalOnboardingService
    {
        private readonly AppDbContext _db;
        private readonly IMapper _mapper;
        private readonly string _uploadRoot; // absolute path base folder
        private readonly string _uploadRel; // configured relative path (for storing DB relative paths)

        private static readonly string[] AllowedExtensions = new[] { ".pdf", ".jpg", ".jpeg", ".png" };
        private const long MaxFileBytes = 10 * 1024 * 1024; // 10 MB

        public ProfessionalOnboardingService(AppDbContext db, IMapper mapper, IConfiguration config)
        {
            _db = db ?? throw new ArgumentNullException(nameof(db));
            _mapper = mapper ?? throw new ArgumentNullException(nameof(mapper));

            // Read configured relative path (default to "Uploads/Documents")
            _uploadRel = config.GetValue<string>("Uploads:DocumentsPath") ?? "Uploads/Documents";

            // Build absolute path based on current working directory to avoid some
            // Path.GetFullPath surprises on certain environments.
            _uploadRoot = Path.Combine(Directory.GetCurrentDirectory(), _uploadRel);
            // DO NOT create directories here (avoid throwing during DI / app startup).
            // Directories will be created lazily during upload.
        }

        public async Task<ProfessionalDto> RegisterProfessionalAsync(ProfessionalRegisterDto dto, CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();

            // Validate user exists
            var user = await _db.Users.FirstOrDefaultAsync(u => u.Id == dto.UserId && !u.IsDeleted, cancellationToken);
            if (user == null) throw new ArgumentException("User not found");

            // Optional: validate city exists if provided
            if (dto.CityId.HasValue)
            {
                var cityExists = await _db.Cities.AnyAsync(c => c.Id == dto.CityId.Value && !c.IsDeleted, cancellationToken);
                if (!cityExists) throw new ArgumentException("City not found");
            }

            // If a professional already exists for this user, return it
            var existing = await _db.Professionals.FirstOrDefaultAsync(p => p.UserId == dto.UserId && !p.IsDeleted, cancellationToken);
            if (existing != null)
            {
                return _mapper.Map<ProfessionalDto>(existing);
            }

            var prof = new Professional
            {
                Id = Guid.NewGuid(),
                UserId = dto.UserId,
                DisplayName = dto.DisplayName,
                Bio = dto.Bio,
                CityId = dto.CityId,
                Rating = 0m,
                IsVerified = false,
                CreatedAt = DateTime.UtcNow,
                IsDeleted = false
            };

            _db.Professionals.Add(prof);
            await _db.SaveChangesAsync(cancellationToken);

            return _mapper.Map<ProfessionalDto>(prof);
        }

        public async Task<List<DocumentUploadResultDto>> ListDocumentsForProfessionalAsync(Guid professionalId, CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();

            var docs = await _db.Documents
                .AsNoTracking()
                .Where(d => d.ProfessionalId == professionalId && !d.IsDeleted)
                .OrderByDescending(d => d.CreatedAt)
                .ToListAsync(cancellationToken);

            return docs.Select(d => new DocumentUploadResultDto
            {
                Id = d.Id,
                ProfessionalId = d.ProfessionalId,
                UserId = d.UserId,
                FileName = d.FileName,
                FilePath = d.FilePath,
                DocumentType = d.DocumentType,
                CreatedAt = d.CreatedAt
            }).ToList();
        }

        public async Task<bool> ApproveDocumentAsync(int documentId, DocumentApproveDto dto, CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();

            var doc = await _db.Documents.FirstOrDefaultAsync(d => d.Id == documentId && !d.IsDeleted, cancellationToken);
            if (doc == null) return false;

            // Mark professional verified (business rule: approving any KYC doc marks verified)
            var prof = await _db.Professionals.FirstOrDefaultAsync(p => p.Id == doc.ProfessionalId && !p.IsDeleted, cancellationToken);
            if (prof == null) throw new ArgumentException("Professional not found");

            prof.IsVerified = true;
            prof.UpdatedAt = DateTime.UtcNow;

            // Optionally record approval note — we don't have a notes table; we can extend later.
            await _db.SaveChangesAsync(cancellationToken);
            return true;
        }

        public async Task<bool> RejectDocumentAsync(int documentId, string? reason, CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();

            var doc = await _db.Documents.FirstOrDefaultAsync(d => d.Id == documentId && !d.IsDeleted, cancellationToken);
            if (doc == null) return false;

            // soft-delete the document (admin can ask user to re-upload)
            doc.IsDeleted = true;
            doc.UpdatedAt = DateTime.UtcNow;

            // Optionally record reason via Notification (not implemented here)
            await _db.SaveChangesAsync(cancellationToken);
            return true;
        }

        public async Task<DocumentUploadResultDto> UploadDocumentAsync(Guid professionalId, IFormFile file, string documentType, CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();

            if (file == null || file.Length == 0) throw new ArgumentException("File is required");
            if (file.Length > MaxFileBytes) throw new ArgumentException($"File too large. Max {MaxFileBytes} bytes");

            var ext = Path.GetExtension(file.FileName).ToLowerInvariant();
            if (!AllowedExtensions.Contains(ext)) throw new ArgumentException("File type not allowed");

            var prof = await _db.Professionals.FirstOrDefaultAsync(p => p.Id == professionalId && !p.IsDeleted, cancellationToken);
            if (prof == null) throw new ArgumentException("Professional not found");

            // prepare folder lazily and robustly
            var profFolderRel = Path.Combine(_uploadRel, professionalId.ToString());
            var profFolderAbs = Path.Combine(Directory.GetCurrentDirectory(), profFolderRel);

            try
            {
                Directory.CreateDirectory(profFolderAbs); // safe to call repeatedly; will not throw if exists (but may throw for permission - handled by try)
            }
            catch (Exception ex)
            {
                // bubble a clear exception (so startup won't crash but the controller returns a 400/500 for uploads only)
                throw new InvalidOperationException("Unable to prepare upload folder on server. Check server permissions and configured Uploads:DocumentsPath.", ex);
            }

            // unique filename on disk
            var safeName = Path.GetFileNameWithoutExtension(file.FileName);
            var fileName = $"{DateTime.UtcNow:yyyyMMddHHmmss}_{Guid.NewGuid().ToString().Substring(0, 8)}{ext}";
            var fileAbsPath = Path.Combine(profFolderAbs, fileName);

            // write file
            await using (var stream = new FileStream(fileAbsPath, FileMode.Create))
            {
                await file.CopyToAsync(stream, cancellationToken);
            }

            // Store a relative path in DB (relative to app base). This keeps DB portable.
            var storedRelativePath = Path.Combine(_uploadRel, professionalId.ToString(), fileName).Replace('\\', '/');

            var doc = new Document
            {
                ProfessionalId = professionalId,
                UserId = prof.UserId,
                FileName = file.FileName,
                FilePath = storedRelativePath, // e.g. "Uploads/Documents/{professionalId}/20251117_..."
                DocumentType = documentType,
                CreatedAt = DateTime.UtcNow,
                IsDeleted = false
            };

            _db.Documents.Add(doc);
            await _db.SaveChangesAsync(cancellationToken);

            return new DocumentUploadResultDto
            {
                Id = doc.Id,
                ProfessionalId = doc.ProfessionalId,
                UserId = doc.UserId,
                FileName = doc.FileName,
                FilePath = doc.FilePath,
                DocumentType = doc.DocumentType,
                CreatedAt = doc.CreatedAt
            };
        }

        public async Task<FileStream?> DownloadDocumentStreamAsync(int documentId, CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();

            var doc = await _db.Documents.AsNoTracking().FirstOrDefaultAsync(d => d.Id == documentId && !d.IsDeleted, cancellationToken);
            if (doc == null) return null;

            // Stored path is relative to app base, e.g. "Uploads/Documents/{professionalId}/file.ext"
            var relPath = doc.FilePath ?? string.Empty;
            string absPath;

            if (Path.IsPathRooted(relPath))
            {
                absPath = relPath;
            }
            else
            {
                absPath = Path.Combine(Directory.GetCurrentDirectory(), relPath);
            }

            if (!File.Exists(absPath)) return null;

            // open read-only stream
            var fs = new FileStream(absPath, FileMode.Open, FileAccess.Read, FileShare.Read);
            return fs;
        }
    }
}
