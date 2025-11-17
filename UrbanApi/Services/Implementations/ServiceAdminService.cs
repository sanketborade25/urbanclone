using AutoMapper;
using Microsoft.EntityFrameworkCore;
using UrbanApi.Data;
using UrbanApi.Dto;
using UrbanApi.Models;
using UrbanApi.Services.Interfaces;

namespace UrbanApi.Services.Implementations
{
    public class ServiceAdminService : IServiceAdminService
    {
        private readonly AppDbContext _db;
        private readonly IMapper _mapper;

        public ServiceAdminService(AppDbContext db, IMapper mapper)
        {
            _db = db ?? throw new ArgumentNullException(nameof(db));
            _mapper = mapper ?? throw new ArgumentNullException(nameof(mapper));
        }

        public async Task<ServiceDetailDto> CreateAsync(ServiceCreateDto dto, CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();

            // Validate category exists
            var catExists = await _db.Categories.AnyAsync(c => c.Id == dto.CategoryId && !c.IsDeleted, cancellationToken);
            if (!catExists) throw new ArgumentException("Category not found");

            if (dto.CityId.HasValue)
            {
                var cityExists = await _db.Cities.AnyAsync(c => c.Id == dto.CityId.Value && !c.IsDeleted, cancellationToken);
                if (!cityExists) throw new ArgumentException("City not found");
            }

            var entity = new Service
            {
                CategoryId = dto.CategoryId,
                CityId = dto.CityId,
                Title = dto.Title,
                ShortDescription = dto.ShortDescription,
                LongDescription = dto.LongDescription,
                BasePrice = dto.BasePrice,
                DurationMinutes = dto.DurationMinutes,
                IsActive = dto.IsActive,
                CreatedAt = DateTime.UtcNow,
                IsDeleted = false
            };

            // Add options if any
            if (dto.Options != null && dto.Options.Any())
            {
                entity.Options = dto.Options.Select(o => new ServiceOption
                {
                    Name = o.Name,
                    Price = o.Price,
                    DurationMinutes = o.DurationMinutes,
                    CreatedAt = DateTime.UtcNow,
                    IsDeleted = false
                }).ToList();
            }

            await using var tx = await _db.Database.BeginTransactionAsync(cancellationToken);
            try
            {
                _db.Services.Add(entity);
                await _db.SaveChangesAsync(cancellationToken);

                await tx.CommitAsync(cancellationToken);

                // return full detail
                return await GetByIdAsync(entity.Id, cancellationToken) ?? throw new Exception("Failed to read service after create");
            }
            catch
            {
                try { await tx.RollbackAsync(cancellationToken); } catch { }
                throw;
            }
        }

        public async Task<ServiceDetailDto?> GetByIdAsync(int id, CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();

            var svc = await _db.Services
                .AsNoTracking()
                .Include(s => s.Options)
                .Include(s => s.Category)
                .Include(s => s.City)
                .FirstOrDefaultAsync(s => s.Id == id && !s.IsDeleted, cancellationToken);

            if (svc == null) return null;

            var dto = new ServiceDetailDto
            {
                Id = svc.Id,
                CategoryId = svc.CategoryId,
                CityId = svc.CityId,
                Title = svc.Title,
                ShortDescription = svc.ShortDescription,
                LongDescription = svc.LongDescription,
                BasePrice = svc.BasePrice,
                DurationMinutes = svc.DurationMinutes,
                IsActive = svc.IsActive,
                CategoryName = svc.Category?.Name,
                CityName = svc.City?.Name,
                Options = svc.Options?.Where(o => !o.IsDeleted).Select(o => new ServiceOptionDto
                {
                    Id = o.Id,
                    ServiceId = o.ServiceId,
                    Name = o.Name,
                    Price = o.Price,
                    DurationMinutes = o.DurationMinutes
                }).ToList() ?? new List<ServiceOptionDto>()
            };

            return dto;
        }

        public async Task<List<ServiceListItemDto>> GetAllAsync(CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();

            var items = await _db.Services
                .AsNoTracking()
                .Where(s => !s.IsDeleted)
                .OrderBy(s => s.Title)
                .Select(s => new ServiceListItemDto
                {
                    Id = s.Id,
                    CategoryId = s.CategoryId,
                    CityId = s.CityId,
                    Title = s.Title,
                    ShortDescription = s.ShortDescription,
                    BasePrice = s.BasePrice,
                    DurationMinutes = s.DurationMinutes,
                    IsActive = s.IsActive
                })
                .ToListAsync(cancellationToken);

            return items;
        }

        public async Task<bool> UpdateAsync(int id, ServiceUpdateDto dto, CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();

            var svc = await _db.Services
                .Include(s => s.Options)
                .FirstOrDefaultAsync(s => s.Id == id && !s.IsDeleted, cancellationToken);

            if (svc == null) return false;

            // Validate category / city
            var catExists = await _db.Categories.AnyAsync(c => c.Id == dto.CategoryId && !c.IsDeleted, cancellationToken);
            if (!catExists) throw new ArgumentException("Category not found");

            if (dto.CityId.HasValue)
            {
                var cityExists = await _db.Cities.AnyAsync(c => c.Id == dto.CityId.Value && !c.IsDeleted, cancellationToken);
                if (!cityExists) throw new ArgumentException("City not found");
            }

            svc.CategoryId = dto.CategoryId;
            svc.CityId = dto.CityId;
            svc.Title = dto.Title;
            svc.ShortDescription = dto.ShortDescription;
            svc.LongDescription = dto.LongDescription;
            svc.BasePrice = dto.BasePrice;
            svc.DurationMinutes = dto.DurationMinutes;
            svc.IsActive = dto.IsActive;
            svc.UpdatedAt = DateTime.UtcNow;

            // Sync options:
            // Strategy: soft-delete existing options not present in dto, update existing by matching Name+Price (or Id if client provided Id — but we didn't define Id here).
            // Simpler approach: mark all existing as deleted, create new ones from dto (keeps history). If you prefer update-by-id, we can adapt.
            var existingOptions = svc.Options?.Where(o => !o.IsDeleted).ToList() ?? new List<ServiceOption>();
            if (existingOptions.Any())
            {
                foreach (var ex in existingOptions)
                {
                    ex.IsDeleted = true;
                    ex.UpdatedAt = DateTime.UtcNow;
                }
            }

            // Add new options from DTO
            if (dto.Options != null && dto.Options.Any())
            {
                var newOptions = dto.Options.Select(o => new ServiceOption
                {
                    ServiceId = svc.Id,
                    Name = o.Name,
                    Price = o.Price,
                    DurationMinutes = o.DurationMinutes,
                    CreatedAt = DateTime.UtcNow,
                    IsDeleted = false
                }).ToList();

                _db.ServiceOptions.AddRange(newOptions);
            }

            await _db.SaveChangesAsync(cancellationToken);
            return true;
        }

        public async Task<bool> DeleteAsync(int id, CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();

            var svc = await _db.Services
                .Include(s => s.Options)
                .FirstOrDefaultAsync(s => s.Id == id && !s.IsDeleted, cancellationToken);

            if (svc == null) return false;

            svc.IsDeleted = true;
            svc.UpdatedAt = DateTime.UtcNow;

            // Optionally soft-delete options too
            if (svc.Options != null)
            {
                foreach (var o in svc.Options.Where(x => !x.IsDeleted))
                {
                    o.IsDeleted = true;
                    o.UpdatedAt = DateTime.UtcNow;
                }
            }

            await _db.SaveChangesAsync(cancellationToken);
            return true;
        }
    }
}
