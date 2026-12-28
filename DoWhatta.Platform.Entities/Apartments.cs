    using System.Collections.Generic;
    using System.ComponentModel.DataAnnotations;
    using DoWhatta.Platform.Entities;

namespace DoWhatta.Platform.Entities
{
    public class Apartments : BaseEntity, ISoftDeletable, IOrganizationScoped
    {
        public bool IsDeleted { get; set; }
        public int OrganizationId { get; set; }

        [Key]
        public int Id { get; set; }

        [Required]
        public string ApartmentName { get; set; }

        [Required]
        public string Address { get; set; }
        public string? City { get; set; }
        public string? Pincode { get; set; }
        public string? ContactPerson { get; set; }
        public string? ContactNumber { get; set; }
        public string? Email { get; set; }
        public string? SupportedEventTypes { get; set; }
        public string? AllowedPromotions { get; set; }
        public string? AvailableAmenities { get; set; }
        [Required]
        public bool IsBookingAdvanceRequired { get; set; }
        public decimal BookingCharges { get; set; }
        [Required]
        public int BookingWindowDays { get; set; }
        public string? NoiseRestrictionTime { get; set; }
        public int MaxVisitorsAllowed { get; set; }
        public string? SecurityProtocols { get; set; }
        public int FieldPartnerID { get; set; }
        /// <summary>Where the apartment is (pinned by the apartment partner on the map). Both null when not given.</summary>
        public decimal? Latitude { get; set; }
        public decimal? Longitude { get; set; }
        public string? State { get; set; }
        public int? TotalHouseholds { get; set; }
        /// <summary>Comma-separated ids of uploaded photo files (api/product/files), at most 10.</summary>
        public string? Photos { get; set; }
    }
}