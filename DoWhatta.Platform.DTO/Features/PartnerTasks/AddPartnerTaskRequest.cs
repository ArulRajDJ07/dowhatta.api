using System.ComponentModel.DataAnnotations;
using DoWhatta.Platform.DTO.Model;

namespace DoWhatta.Platform.DTO.Features.PartnerTasks.Models
{
    public class AddPartnerTaskRequest : BaseModel
    {
        [Required]
        public int FieldPartnerId { get; set; }
        public int? ApartmentId { get; set; }
        [Required]
        [MaxLength(256)]
        public string Title { get; set; } = default!;
        [Required]
        [MaxLength(50)]
        public string TaskType { get; set; } = default!;
        [MaxLength(256)]
        public string? Location { get; set; }
        [MaxLength(500)]
        public string? Address { get; set; }
        public decimal? Latitude { get; set; }
        public decimal? Longitude { get; set; }
        [Required]
        public DateTime ScheduledDate { get; set; }
        public TimeSpan? StartTime { get; set; }
        public TimeSpan? EndTime { get; set; }
        [Required]
        [MaxLength(50)]
        public string Status { get; set; } = default!;
        [MaxLength(1000)]
        public string? Notes { get; set; }
    }
}
