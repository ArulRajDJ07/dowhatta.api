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
        public void Numbers_given_as_numbers_or_text_are_kept_and_junk_still_fails()
        {
            var ok = JsonSerializer.Deserialize<AddApartmentsRequest>("{\"apartmentName\":\"A\",\"address\":\"B\",\"bookingCharges\":1500.5,\"bookingWindowDays\":\"30\",\"maxVisitorsAllowed\":12}", Web)!;
            Assert.Equal(1500.5m, ok.BookingCharges);
            Assert.Equal(30, ok.BookingWindowDays);
            Assert.Equal(12, ok.MaxVisitorsAllowed);
            Assert.Throws<JsonException>(() => JsonSerializer.Deserialize<AddApartmentsRequest>("{\"bookingCharges\":\"abc\"}", Web));
        }
    }
}
