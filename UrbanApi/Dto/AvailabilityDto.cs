using System;

namespace UrbanApi.Dto
{
    public class AvailabilityDto
    {
        public int Id { get; set; }
        public Guid ProfessionalId { get; set; }
        public DateTime Start { get; set; }
        public DateTime End { get; set; }
        public bool IsAvailable { get; set; }
    }

    public class AvailabilityCreateDto
    {
        public Guid ProfessionalId { get; set; }
        public DateTime Start { get; set; }
        public DateTime End { get; set; }
        public bool IsAvailable { get; set; } = true;
    }

    public class AvailabilityUpdateDto
    {
        public DateTime Start { get; set; }
        public DateTime End { get; set; }
        public bool IsAvailable { get; set; }
    }
}
