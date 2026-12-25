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


        [System.Text.Json.Serialization.JsonConverter(typeof(DoWhatta.Platform.DTO.Features.Apartmentss.TextOrListConverter))]


        public string? SupportedEventTypes { get; set; }


        [System.Text.Json.Serialization.JsonConverter(typeof(DoWhatta.Platform.DTO.Features.Apartmentss.TextOrListConverter))]


        public string? AllowedPromotions { get; set; }


        [System.Text.Json.Serialization.JsonConverter(typeof(DoWhatta.Platform.DTO.Features.Apartmentss.TextOrListConverter))]


        public string? AvailableAmenities { get; set; }

        [Required]
        public bool IsBookingAdvanceRequired { get; set; }


        /// <summary>Optional: empty or missing is stored as 0.</summary>
        [System.Text.Json.Serialization.JsonConverter(typeof(EmptyAsNullConverter<decimal>))]
        public decimal? BookingCharges { get; set; }
        [System.ComponentModel.DataAnnotations.Range(-90, 90)]
        public decimal? Latitude { get; set; }
        [System.ComponentModel.DataAnnotations.Range(-180, 180)]
        public decimal? Longitude { get; set; }

        /// <summary>
        /// The map pin as one text value, "latitude,longitude", as the web's location picker posts it. Setting it fills
        /// Latitude and Longitude; text that is not a valid position leaves them as they were.
        /// </summary>
        public string? Position
        {
            get => Latitude.HasValue && Longitude.HasValue ? string.Create(System.Globalization.CultureInfo.InvariantCulture, $"{Latitude},{Longitude}") : null;
            set
            {
                var bits = (value ?? "").Split(',', StringSplitOptions.TrimEntries);
                if (bits.Length == 2
                    && decimal.TryParse(bits[0], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var lat)
                    && decimal.TryParse(bits[1], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var lng)
                    && lat is >= -90 and <= 90 && lng is >= -180 and <= 180 && !(lat == 0 && lng == 0))
                    (Latitude, Longitude) = (lat, lng);
            }
        }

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