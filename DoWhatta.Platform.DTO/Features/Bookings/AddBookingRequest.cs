using System.ComponentModel.DataAnnotations;
using DoWhatta.Platform.DTO.Model;

namespace DoWhatta.Platform.DTO.Features.Bookings.Models
{
    public class AddBookingRequest : BaseModel
    {
        [Required]
        public int BrandId { get; set; }
        [Required]
        public int ApartmentId { get; set; }
        [Required]
        public int EventId { get; set; }
        [Required]
        public DateTime BookingDate { get; set; }
        [Required]
        [MaxLength(50)]
        public string TimeSlot { get; set; } = default!;
        [Required]
        public decimal Amount { get; set; }
        [MaxLength(1000)]
        public string? CampaignNotes { get; set; }
        /// <summary>Optional on create (the server sets Pending); required in practice on update, which checks it in code.</summary>
        [MaxLength(50)]
        public string? Status { get; set; }
    }
}
