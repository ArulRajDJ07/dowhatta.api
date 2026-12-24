using System.ComponentModel.DataAnnotations;
using DoWhatta.Platform.DTO.Model;

namespace DoWhatta.Platform.DTO.Features.Apartmentss.Models
{
    public class AddApartmentsRequest : BaseModel
    {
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


        /// <summary>Optional: empty or missing is stored as 0.</summary>
        [System.Text.Json.Serialization.JsonConverter(typeof(EmptyAsNullConverter<decimal>))]
        public decimal? BookingCharges { get; set; }

        /// <summary>Optional: empty or missing is stored as 0.</summary>
        [System.Text.Json.Serialization.JsonConverter(typeof(EmptyAsNullConverter<int>))]
        public int? BookingWindowDays { get; set; }


        public string? NoiseRestrictionTime { get; set; }


        /// <summary>Optional: empty or missing is stored as 0.</summary>
        [System.Text.Json.Serialization.JsonConverter(typeof(EmptyAsNullConverter<int>))]
        public int? MaxVisitorsAllowed { get; set; }


        public string? SecurityProtocols { get; set; }


        public string? State { get; set; }

        /// <summary>Optional: empty or missing is stored as null.</summary>
        [System.Text.Json.Serialization.JsonConverter(typeof(EmptyAsNullConverter<int>))]
        public int? TotalHouseholds { get; set; }

        /// <summary>Comma-separated ids of files uploaded through api/product/files.</summary>
        public string? Photos { get; set; }
    }
}