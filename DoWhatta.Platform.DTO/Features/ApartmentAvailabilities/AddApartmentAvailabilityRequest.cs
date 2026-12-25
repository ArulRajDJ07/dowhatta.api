using System.ComponentModel.DataAnnotations;
using DoWhatta.Platform.DTO.Model;

namespace DoWhatta.Platform.DTO.Features.ApartmentAvailabilities.Models
{
    public class AddApartmentAvailabilityRequest : BaseModel
    {
        [Required]
        public int ApartmentId { get; set; }
        [Required]
        public bool IsListingEnabled { get; set; }
        [Required]
        public bool EnableEntireWeek { get; set; }
        [MaxLength(100)]
        [System.Text.Json.Serialization.JsonConverter(typeof(DoWhatta.Platform.DTO.Features.Apartmentss.TextOrListConverter))]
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
