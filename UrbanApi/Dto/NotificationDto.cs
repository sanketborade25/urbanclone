using System;

namespace UrbanApi.Dto
{
    //public class NotificationDto
    //{
    //    public int Id { get; set; }
    //    public Guid? UserId { get; set; }
    //    public Guid? ProfessionalId { get; set; }
    //    public string Title { get; set; } = null!;
    //    public string? Message { get; set; }
    //    public bool IsRead { get; set; }
    //}

    //public class NotificationCreateDto
    //{
    //    public Guid? UserId { get; set; }
    //    public Guid? ProfessionalId { get; set; }
    //    public string Title { get; set; } = null!;
    //    public string? Message { get; set; }
    //}
    public class NotificationCreateDto
    {
        public Guid? UserId { get; set; }
        public Guid? ProfessionalId { get; set; }

        // short title shown in UI / push
        public string Title { get; set; } = string.Empty;

        // longer message / email body
        public string Message { get; set; } = string.Empty;

        // optional metadata (json string / small)
        public string? MetaJson { get; set; }
    }

    public class NotificationDto
    {
        public int Id { get; set; }
        public Guid? UserId { get; set; }
        public Guid? ProfessionalId { get; set; }
        public string Title { get; set; } = string.Empty;
        public string Message { get; set; } = string.Empty;
        public bool IsRead { get; set; }
        public DateTime CreatedAt { get; set; }
    }
}
