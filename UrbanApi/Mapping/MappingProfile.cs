using AutoMapper;
using UrbanApi.Dto;
using UrbanApi.Models;
using static System.Runtime.InteropServices.JavaScript.JSType;

namespace UrbanApi.Mapping
{
    public class MappingProfile : Profile
    {
        public MappingProfile()
        {
            // City
            CreateMap<City, CityDto>().ReverseMap();
            CreateMap<CityCreateDto, City>();

            // Category
            CreateMap<Category, CategoryDto>().ReverseMap();
            CreateMap<CategoryCreateDto, Category>();

            // Service
            CreateMap<Service, ServiceDto>().ReverseMap();
            CreateMap<ServiceCreateDto, Service>();

            // ServiceOption
            CreateMap<ServiceOption, ServiceOptionDto>().ReverseMap();
            CreateMap<ServiceOptionCreateDto, ServiceOption>();

            // User
            CreateMap<User, UserDto>().ReverseMap();
            CreateMap<UserCreateDto, User>();

            // Professional
            CreateMap<Professional, ProfessionalDto>().ReverseMap();
            CreateMap<ProfessionalCreateDto, Professional>();

            // Address
            CreateMap<Address, AddressDto>().ReverseMap();
            CreateMap<AddressCreateDto, Address>();

            // Booking & BookingItem
            CreateMap<Booking, BookingDto>().ReverseMap();
            CreateMap<BookingCreateDto, Booking>();
            CreateMap<BookingItem, BookingItemDto>().ReverseMap();
            CreateMap<BookingItemCreateDto, BookingItem>();

            // Payment
            CreateMap<Payment, PaymentDto>().ReverseMap();
            CreateMap<PaymentCreateDto, Payment>();

            // Review
            CreateMap<Review, ReviewDto>().ReverseMap();
            CreateMap<ReviewCreateDto, Review>();

            // Availability
            CreateMap<Availability, AvailabilityDto>().ReverseMap();
            CreateMap<AvailabilityCreateDto, Availability>();

            // Document
            CreateMap<Document, DocumentDto>().ReverseMap();
            CreateMap<DocumentCreateDto, Document>();

            // Coupon
            CreateMap<Coupon, CouponDto>().ReverseMap();
            CreateMap<CouponCreateDto, Coupon>();

            // Notification
            CreateMap<Notification, NotificationDto>().ReverseMap();
            CreateMap<NotificationCreateDto, Notification>();

            // Availability
            CreateMap<Availability, AvailabilityDto>();
            CreateMap<AvailabilityCreateDto, Availability>();
            CreateMap<AvailabilityUpdateDto, Availability>();

            //Service detailed mappings
            CreateMap<Service, ServiceListItemDto>();
            CreateMap<Service, ServiceDetailDto>()
                .ForMember(dest => dest.CategoryName, opt => opt.MapFrom(s => s.Category != null ? s.Category.Name : null))
                .ForMember(dest => dest.CityName, opt => opt.MapFrom(s => s.City != null ? s.City.Name : null))
                .ForMember(dest => dest.Options, opt => opt.MapFrom(s => s.Options)); // requires ServiceOption -> ServiceOptionDto mapping

            //
            // PROFESSIONAL → DTO
            //
            CreateMap<Professional, ProfessionalDto>()
                .ForMember(d => d.Id, opt => opt.MapFrom(s => s.Id))
                .ForMember(d => d.UserId, opt => opt.MapFrom(s => s.UserId))
                .ForMember(d => d.DisplayName, opt => opt.MapFrom(s => s.DisplayName))
                .ForMember(d => d.Rating, opt => opt.MapFrom(s => s.Rating))
                .ForMember(d => d.IsVerified, opt => opt.MapFrom(s => s.IsVerified))
                .ForMember(d => d.CityId, opt => opt.MapFrom(s => s.CityId));

            //
            // PROFESSIONAL CREATE DTO → ENTITY
            //
            CreateMap<ProfessionalCreateDto, Professional>()
                .ForMember(d => d.Id, opt => opt.Ignore())           // GUID generated in DB/service
                .ForMember(d => d.Bio, opt => opt.Ignore())          // ProfessionalCreateDto has no Bio
                .ForMember(d => d.Rating, opt => opt.Ignore())
                .ForMember(d => d.IsVerified, opt => opt.Ignore())
                .ForMember(d => d.CreatedAt, opt => opt.Ignore())
                .ForMember(d => d.UpdatedAt, opt => opt.Ignore())
                .ForMember(d => d.CreatedBy, opt => opt.Ignore())
                .ForMember(d => d.UpdatedBy, opt => opt.Ignore())
                .ForMember(d => d.IsDeleted, opt => opt.Ignore());

            //
            // PROFESSIONAL REGISTER DTO (used by Onboarding) → ENTITY
            //
            CreateMap<ProfessionalRegisterDto, Professional>()
                .ForMember(d => d.Id, opt => opt.Ignore())           // generated manually
                .ForMember(d => d.DisplayName, opt => opt.MapFrom(s => s.DisplayName))
                .ForMember(d => d.Bio, opt => opt.MapFrom(s => s.Bio))
                .ForMember(d => d.CityId, opt => opt.MapFrom(s => s.CityId))
                .ForMember(d => d.Rating, opt => opt.Ignore())
                .ForMember(d => d.IsVerified, opt => opt.Ignore())
                .ForMember(d => d.CreatedAt, opt => opt.Ignore())
                .ForMember(d => d.UpdatedAt, opt => opt.Ignore())
                .ForMember(d => d.CreatedBy, opt => opt.Ignore())
                .ForMember(d => d.UpdatedBy, opt => opt.Ignore())
                .ForMember(d => d.IsDeleted, opt => opt.Ignore());

            //
            // REVIEW → ReviewDto
            //
            CreateMap<Review, ReviewDto>()
                .ForMember(d => d.Id, opt => opt.MapFrom(s => s.Id))
                .ForMember(d => d.BookingId, opt => opt.MapFrom(s => s.BookingId))
                .ForMember(d => d.ProfessionalId, opt => opt.MapFrom(s => s.ProfessionalId))
                .ForMember(d => d.UserId, opt => opt.MapFrom(s => s.UserId))
                .ForMember(d => d.Rating, opt => opt.MapFrom(s => s.Rating))
                .ForMember(d => d.Comment, opt => opt.MapFrom(s => s.Comment));

            //
            // REVIEW CREATE DTO → ENTITY
            //
            CreateMap<ReviewCreateDto, Review>()
                .ForMember(d => d.Id, opt => opt.Ignore())
                .ForMember(d => d.CreatedAt, opt => opt.Ignore())
                .ForMember(d => d.UpdatedAt, opt => opt.Ignore())
                .ForMember(d => d.CreatedBy, opt => opt.Ignore())
                .ForMember(d => d.UpdatedBy, opt => opt.Ignore())
                .ForMember(d => d.IsDeleted, opt => opt.Ignore());

            //
            // DOCUMENT → DocumentUploadResultDto
            //
            CreateMap<Document, DocumentUploadResultDto>()
                .ForMember(d => d.Id, opt => opt.MapFrom(s => s.Id))
                .ForMember(d => d.ProfessionalId, opt => opt.MapFrom(s => s.ProfessionalId))
                .ForMember(d => d.UserId, opt => opt.MapFrom(s => s.UserId))
                .ForMember(d => d.FileName, opt => opt.MapFrom(s => s.FileName))
                .ForMember(d => d.FilePath, opt => opt.MapFrom(s => s.FilePath))
                .ForMember(d => d.DocumentType, opt => opt.MapFrom(s => s.DocumentType))
                .ForMember(d => d.CreatedAt, opt => opt.MapFrom(s => s.CreatedAt));

            //
            // SUMMARY DTO is built manually → no AutoMapper needed
            //

            // NOTIFICATION → NotificationDto
            CreateMap<Notification, NotificationDto>()
                .ForMember(d => d.Id, opt => opt.MapFrom(s => s.Id))
                .ForMember(d => d.UserId, opt => opt.MapFrom(s => s.UserId))
                .ForMember(d => d.ProfessionalId, opt => opt.MapFrom(s => s.ProfessionalId))
                .ForMember(d => d.Title, opt => opt.MapFrom(s => s.Title))
                .ForMember(d => d.Message, opt => opt.MapFrom(s => s.Message))
                .ForMember(d => d.IsRead, opt => opt.MapFrom(s => s.IsRead))
                .ForMember(d => d.CreatedAt, opt => opt.MapFrom(s => s.CreatedAt));

            // Payment mappings
            CreateMap<Payment, PaymentDto>();

        }
    }
}
