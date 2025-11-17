using AutoMapper;
using Microsoft.EntityFrameworkCore;
using UrbanApi.Data;
using UrbanApi.Dto;
using UrbanApi.Models;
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

        public async Task<PagedResult<ServiceListItemDto>> SearchAsync(int? cityId = null, int? categoryId = null, string? q = null, 
            bool? isActive = null, int page = 1, int pageSize = 20, bool includeOptions = false, bool includeCategoryName = false, 
            bool includeCityName = false, bool includeProfessionalCount = false, CancellationToken cancellationToken = default)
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

            var baseList = await query
                .OrderByDescending(s => s.IsActive)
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

            if (baseList.Count == 0)
            {
                return new PagedResult<ServiceListItemDto>
                {
                    Page = page,
                    PageSize = pageSize,
                    Total = total,
                    Items = baseList
                };
            }

            var serviceIds = baseList.Select(s => s.Id).ToList();
            // Pre-fetch category names / city names / professional counts if requested
            Dictionary<int, string?>? categoryMap = null;
            Dictionary<int, string?>? cityMap = null;
            Dictionary<int, int>? professionalCountMap = null;

            if (includeCategoryName)
            {
                var catIds = baseList.Select(b => b.CategoryId).Distinct().ToList();
                categoryMap = await _db.Categories
                    .AsNoTracking()
                    .Where(c => catIds.Contains(c.Id) && !c.IsDeleted)
                    .ToDictionaryAsync(c => c.Id, c => c.Name, cancellationToken);
            }

            if (includeCityName)
            {
                var cityIds = baseList.Where(b => b.CityId.HasValue).Select(b => b.CityId!.Value).Distinct().ToList();
                cityMap = await _db.Cities
                    .AsNoTracking()
                    .Where(c => cityIds.Contains(c.Id) && !c.IsDeleted)
                    .ToDictionaryAsync(c => c.Id, c => c.Name, cancellationToken);
            }

            if (includeProfessionalCount)
            {
                // ASSUMPTION: professional "can deliver" if they are in the same city as the service.
                // Count non-deleted professionals by cityId.
                var cityIdsForCount = baseList.Where(b => b.CityId.HasValue).Select(b => b.CityId!.Value).Distinct().ToList();

                // If service.CityId is null for some services, professionalCount remains null
                var profCounts = await _db.Professionals
                    .AsNoTracking()
                    .Where(p => !p.IsDeleted && p.CityId.HasValue && cityIdsForCount.Contains(p.CityId.Value))
                    .GroupBy(p => p.CityId!.Value)
                    .Select(g => new { CityId = g.Key, Count = g.Count() })
                    .ToListAsync(cancellationToken);

                professionalCountMap = profCounts.ToDictionary(x => x.CityId, x => x.Count);
            }

            // Include options if requested
            List<ServiceOption>? optionsList = null;
            if (includeOptions)
            {
                optionsList = await _db.ServiceOptions
                    .AsNoTracking()
                    .Where(o => !o.IsDeleted && serviceIds.Contains(o.ServiceId))
                    .OrderBy(o => o.Price)
                    .ToListAsync(cancellationToken);
            }

            // Fill enriched data
            foreach (var item in baseList)
            {
                if (includeCategoryName && categoryMap != null && categoryMap.TryGetValue(item.CategoryId, out var cname))
                    item.CategoryName = cname;

                if (includeCityName && item.CityId.HasValue && cityMap != null && cityMap.TryGetValue(item.CityId.Value, out var cityname))
                    item.CityName = cityname;

                if (includeProfessionalCount)
                {
                    if (item.CityId.HasValue && professionalCountMap != null && professionalCountMap.TryGetValue(item.CityId.Value, out var cnt))
                        item.ProfessionalCount = cnt;
                    else
                        item.ProfessionalCount = 0;
                }

                if (includeOptions && optionsList != null)
                {
                    item.Options = optionsList
                        .Where(o => o.ServiceId == item.Id)
                        .Take(3)
                        .Select(o => new ServiceOptionDto
                        {
                            Id = o.Id,
                            ServiceId = o.ServiceId,
                            Name = o.Name,
                            Price = o.Price,
                            DurationMinutes = o.DurationMinutes
                        })
                        .ToList();
                }
            }

            return new PagedResult<ServiceListItemDto>
            {
                Page = page,
                PageSize = pageSize,
                Total = total,
                Items = baseList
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

        public async Task<PagedResult<ServiceListItemDto>> GetByCategoryAsync(int categoryId, int page = 1, int pageSize = 20, bool includeOptions = false, CancellationToken cancellationToken = default)
        {
            // This uses SearchAsync but enforces categoryId
            return await SearchAsync(null, categoryId, null, true, page, pageSize, includeOptions: false, includeCategoryName: true, includeCityName: true, includeProfessionalCount: true, cancellationToken);
        }

        public async Task<List<ServiceListItemDto>> TopServicesAsync(int limit = 10, CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();

            if (limit <= 0) limit = 10;

            // Count bookings per service using BookingItems -> group by ServiceId
            var top = await _db.BookingItems
                .AsNoTracking()
                .Where(bi => !bi.IsDeleted) // bookingitems soft-delete check
                .GroupBy(bi => bi.ServiceId)
                .Select(g => new { ServiceId = g.Key, BookingCount = g.Count() })
                .OrderByDescending(x => x.BookingCount)
                .Take(limit)
                .ToListAsync(cancellationToken);

            var svcIds = top.Select(x => x.ServiceId).ToList();

            var services = await _db.Services
                .AsNoTracking()
                .Where(s => svcIds.Contains(s.Id) && !s.IsDeleted)
                .Include(s => s.Category)
                .Include(s => s.City)
                .ToListAsync(cancellationToken);

            // Map to DTO and attach count
            var result = services.Select(s => new ServiceListItemDto
            {
                Id = s.Id,
                CategoryId = s.CategoryId,
                CityId = s.CityId,
                Title = s.Title,
                ShortDescription = s.ShortDescription,
                BasePrice = s.BasePrice,
                DurationMinutes = s.DurationMinutes,
                IsActive = s.IsActive,
                CategoryName = s.Category?.Name,
                CityName = s.City?.Name,
                ProfessionalCount = s.CityId.HasValue ? _db.Professionals.Count(p => !p.IsDeleted && p.CityId == s.CityId) : 0
            }).ToList();

            // Ensure ordering by booking count
            var orderMap = top.ToDictionary(x => x.ServiceId, x => x.BookingCount);
            result = result.OrderByDescending(r => orderMap.ContainsKey(r.Id) ? orderMap[r.Id] : 0).ToList();

            return result;
        }
    }
}
