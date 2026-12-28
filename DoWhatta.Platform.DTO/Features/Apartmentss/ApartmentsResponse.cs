    using DoWhatta.Platform.DTO.Model;
    namespace DoWhatta.Platform.DTO.Features.Apartmentss.Models
    {
        public class ApartmentsResponse : BaseModel
        {
            public int Id { get; set; }

    public string ApartmentName { get; set; }

        public string Address { get; set; }

        public string? City { get; set; }

        public string? Pincode { get; set; }

        public string? ContactPerson { get; set; }

        public string? ContactNumber { get; set; }

        public string? Email { get; set; }

        public string? SupportedEventTypes { get; set; }

        public string? AllowedPromotions { get; set; }

        public string? AvailableAmenities { get; set; }

        public bool IsBookingAdvanceRequired { get; set; }

        public decimal BookingCharges { get; set; }
        public decimal? Latitude { get; set; }
        public decimal? Longitude { get; set; }

        public int BookingWindowDays { get; set; }

        public string? NoiseRestrictionTime { get; set; }

        public int MaxVisitorsAllowed { get; set; }

        public string? SecurityProtocols { get; set; }

        public string? State { get; set; }

        public int? TotalHouseholds { get; set; }

        public string? Photos { get; set; }

        /// <summary>Pending, Approved or Rejected. Only Approved apartments can be listed.</summary>
        public string ApprovalStatus { get; set; } = "Approved";
        }
    }