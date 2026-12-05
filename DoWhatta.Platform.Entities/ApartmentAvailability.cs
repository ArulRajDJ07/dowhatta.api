using System.ComponentModel.DataAnnotations;

namespace DoWhatta.Platform.Entities
{
    /// <summary>Konnet apartment listing availability.</summary>
    public class ApartmentAvailability : BaseEntity, IOrganizationScoped
    {
        public int OrganizationId { get; set; }
        [Required]
        public int ApartmentId { get; set; }
        [Required]
        public bool IsListingEnabled { get; set; }
        [Required]
        public bool EnableEntireWeek { get; set; }
        [MaxLength(100)]
        public string? AvailableDays { get; set; }
        public TimeSpan? StartTime { get; set; }
        public TimeSpan? EndTime { get; set; }
        [Required]
        public bool EnableForMonth { get; set; }
        public DateTime? ValidFrom { get; set; }
        public DateTime? ValidTo { get; set; }
        [Required]
        public bool IsSuspended { get; set; }
    }
}
