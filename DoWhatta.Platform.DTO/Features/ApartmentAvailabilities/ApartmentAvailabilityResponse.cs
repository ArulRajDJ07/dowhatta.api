using DoWhatta.Platform.DTO.Model;

namespace DoWhatta.Platform.DTO.Features.ApartmentAvailabilities.Models
{
    public class ApartmentAvailabilityResponse : BaseModel
    {
        public int Id { get; set; }
        public int OrganizationId { get; set; }
        public int ApartmentId { get; set; }
        public bool IsListingEnabled { get; set; }
        public bool EnableEntireWeek { get; set; }
        public string? AvailableDays { get; set; }
        public TimeSpan? StartTime { get; set; }
        public TimeSpan? EndTime { get; set; }
        public bool EnableForMonth { get; set; }
        public DateTime? ValidFrom { get; set; }
        public DateTime? ValidTo { get; set; }
        public bool IsSuspended { get; set; }
    }
}
