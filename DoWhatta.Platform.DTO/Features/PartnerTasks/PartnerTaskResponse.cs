using DoWhatta.Platform.DTO.Model;

namespace DoWhatta.Platform.DTO.Features.PartnerTasks.Models
{
    public class PartnerTaskResponse : BaseModel
    {
        public int Id { get; set; }
        public int OrganizationId { get; set; }
        public int FieldPartnerId { get; set; }
        public int? ApartmentId { get; set; }
        public string Title { get; set; } = default!;
        public string TaskType { get; set; } = default!;
        public string? Location { get; set; }
        public string? Address { get; set; }
        public decimal? Latitude { get; set; }
        public decimal? Longitude { get; set; }
        public DateTime ScheduledDate { get; set; }
        public TimeSpan? StartTime { get; set; }
        public TimeSpan? EndTime { get; set; }
        public string Status { get; set; } = default!;
        public string? Notes { get; set; }
    }
}
