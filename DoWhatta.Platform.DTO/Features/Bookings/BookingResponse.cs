using DoWhatta.Platform.DTO.Model;

namespace DoWhatta.Platform.DTO.Features.Bookings.Models
{
    public class BookingResponse : BaseModel
    {
        public int Id { get; set; }
        public int OrganizationId { get; set; }
        public int BrandId { get; set; }
        public int ApartmentId { get; set; }
        public int EventId { get; set; }
        public DateTime BookingDate { get; set; }
        public string TimeSlot { get; set; } = default!;
        public decimal Amount { get; set; }
        public string? CampaignNotes { get; set; }
        public string Status { get; set; } = default!;
    }
}
