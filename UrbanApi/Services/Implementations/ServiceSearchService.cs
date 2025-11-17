using AutoMapper;
using Microsoft.EntityFrameworkCore;
using UrbanApi.Data;
using UrbanApi.Dto;
using UrbanApi.Services.Interfaces;

namespace UrbanApi.Services.Implementations
{
    public class ServiceService : IServiceService
    {
        private readonly AppDbContext _db;
        private readonly IMapper _mapper;

        public ServiceService(AppDbContext db, IMapper mapper)
        {
            _db = db ?? throw new ArgumentNullException(nameof(db));
            _mapper = mapper ?? throw new ArgumentNullException(nameof(mapper));
        }

        public async Task<PagedResult<ServiceListItemDto>> SearchAsync(int? cityId = null, int? categoryId = null, string? q = null, bool? isActive = null, int page = 1, int pageSize = 20, CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();

            if (page <= 0) page = 1;
            if (pageSize <= 0) pageSize = 20;

            var query = _db.Services
                .AsNoTracking()
                .Where(s => !s.IsDeleted);

            if (cityId.HasValue)
                query = query.Where(s => s.CityId == cityId.Value);

            if (categoryId.HasValue)
                query = query.Where(s => s.CategoryId == categoryId.Value);

            if (isActive.HasValue)
                query = query.Where(s => s.IsActive == isActive.Value);

            if (!string.IsNullOrWhiteSpace(q))
            {
                var lower = q.Trim().ToLower();
                query = query.Where(s =>
                    EF.Functions.Like(s.Title.ToLower(), $"%{lower}%") ||
                    (s.ShortDescription != null && EF.Functions.Like(s.ShortDescription.ToLower(), $"%{lower}%"))
                );
            }

            var total = await query.LongCountAsync(cancellationToken);

            var items = await query
                .OrderByDescending(s => s.IsActive) // active first
                .ThenBy(s => s.Title)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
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

            return new PagedResult<ServiceListItemDto>
            {
                Page = page,
                PageSize = pageSize,
                Total = total,
                Items = items
            };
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

        public async Task<PagedResult<ServiceListItemDto>> GetByCategoryAsync(int categoryId, int page = 1, int pageSize = 20, CancellationToken cancellationToken = default)
        {
            // This uses SearchAsync but enforces categoryId
            return await SearchAsync(null, categoryId, null, true, page, pageSize, cancellationToken);
        }
    }
}
