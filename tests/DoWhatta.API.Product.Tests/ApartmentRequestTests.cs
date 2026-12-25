using System.Text.Json;
using AutoMapper;
using DoWhatta.API.Product.Apps.Konnet.Features.Apartmentss.Mapper;
using DoWhatta.Platform.DTO.Features.Apartmentss.Models;
using DoWhatta.Platform.Entities;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace DoWhatta.API.Product.Tests
{
    public class ApartmentRequestTests
    {
        private static readonly JsonSerializerOptions Web = new(JsonSerializerDefaults.Web);

        [Theory]
        [InlineData("{\"apartmentName\":\"A\",\"address\":\"B\",\"isBookingAdvanceRequired\":false}")]
        [InlineData("{\"apartmentName\":\"A\",\"address\":\"B\",\"bookingCharges\":\"\",\"bookingWindowDays\":\"\",\"maxVisitorsAllowed\":\"\"}")]
        [InlineData("{\"apartmentName\":\"A\",\"address\":\"B\",\"bookingCharges\":null,\"bookingWindowDays\":null,\"maxVisitorsAllowed\":null}")]
        public void Empty_optional_numbers_are_accepted_and_stored_as_zero(string json)
        {
            var request = JsonSerializer.Deserialize<AddApartmentsRequest>(json, Web)!;
            var entity = new MapperConfiguration(c => c.AddProfile<ApartmentsMapper>(), NullLoggerFactory.Instance).CreateMapper().Map<Apartments>(request);
            Assert.Equal(0m, entity.BookingCharges);
            Assert.Equal(0, entity.BookingWindowDays);
            Assert.Equal(0, entity.MaxVisitorsAllowed);
        }

        [Fact]
        public void Multi_choice_fields_posted_as_a_list_are_stored_as_one_text()
        {
            var request = JsonSerializer.Deserialize<AddApartmentsRequest>(
                "{\"apartmentName\":\"A\",\"address\":\"B\",\"supportedEventTypes\":[\"Product Sampling\",\"Stall / Booth\"],\"allowedPromotions\":[],\"availableAmenities\":\"Gym\"}", Web)!;
            Assert.Equal("Product Sampling, Stall / Booth", request.SupportedEventTypes);
            Assert.Null(request.AllowedPromotions);
            Assert.Equal("Gym", request.AvailableAmenities);
            Assert.Throws<JsonException>(() => JsonSerializer.Deserialize<AddApartmentsRequest>("{\"supportedEventTypes\":[1]}", Web));
            Assert.Throws<JsonException>(() => JsonSerializer.Deserialize<AddApartmentsRequest>("{\"supportedEventTypes\":5}", Web));
        }

        [Fact]
        public void Numbers_given_as_numbers_or_text_are_kept_and_junk_still_fails()
        {
            var ok = JsonSerializer.Deserialize<AddApartmentsRequest>("{\"apartmentName\":\"A\",\"address\":\"B\",\"bookingCharges\":1500.5,\"bookingWindowDays\":\"30\",\"maxVisitorsAllowed\":12}", Web)!;
            Assert.Equal(1500.5m, ok.BookingCharges);
            Assert.Equal(30, ok.BookingWindowDays);
            Assert.Equal(12, ok.MaxVisitorsAllowed);
            Assert.Throws<JsonException>(() => JsonSerializer.Deserialize<AddApartmentsRequest>("{\"bookingCharges\":\"abc\"}", Web));
        }

        [Theory]
        [InlineData("12.9716,77.5946", 12.9716, 77.5946)]
        [InlineData("12.9716, 77.5946", 12.9716, 77.5946)]
        [InlineData("95,77", null, null)]
        [InlineData("0,0", null, null)]
        [InlineData("here", null, null)]
        public void The_map_pin_text_fills_latitude_and_longitude_only_when_valid(string text, double? lat, double? lng)
        {
            var request = JsonSerializer.Deserialize<AddApartmentsRequest>("{\"position\":\"" + text + "\"}", Web)!;
            Assert.Equal((decimal?)lat, request.Latitude);
            Assert.Equal((decimal?)lng, request.Longitude);
        }
    }
}
