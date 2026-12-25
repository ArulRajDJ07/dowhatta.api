using System.ComponentModel.DataAnnotations;

namespace DoWhatta.Platform.Entities
{
    /// <summary>Konnet brand booking of an apartment event.</summary>
    public class Booking : BaseEntity, IOrganizationScoped
    {
        public int OrganizationId { get; set; }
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
        [Required]
        [MaxLength(50)]
        public string Status { get; set; } = default!;
        /// <summary>
        /// The late-cancellation charge recorded when the brand cancelled (0 when it was free, or not cancelled). It is only a
        /// record: nothing in the API collects or refunds money.
        /// </summary>
        public decimal CancellationCharge { get; set; }
    }
}
