using System.Security.Claims;
using System.Text.Json.Nodes;
using DoWhatta.API.Product.Guard;
using DoWhatta.Platform.Core.Runtime.Resolvers;
using DoWhatta.Platform.Core.Runtime.Settings;
using DoWhatta.Platform.DTO.Runtime.Models;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Options;
using Xunit;

namespace DoWhatta.API.Product.Tests
{
    public class PinAndNameTests
    {
        private static readonly FieldDto Pin = new()
        {
            EntityFieldName = "Pincode", Name = "PIN code", FieldType = "MaskedInput", IsVisible = true,
            ValidationRulesJson = "{\"pattern\":\"^\\\\d{6}$\",\"message\":\"Enter a 6-digit PIN code\"}"
        };

        [Theory]
        [InlineData("560001", true)]
        [InlineData("56001", false)]
        [InlineData("5600012", false)]
        [InlineData("56000a", false)]
        public void Pin_pattern_and_message(string value, bool ok)
        {
            var errors = FieldValidator.Validate([Pin], new JsonObject { ["Pincode"] = value });
            Assert.Equal(ok, errors.Count == 0);
            if (!ok) Assert.Equal("Enter a 6-digit PIN code", errors["Pincode"][0]);
        }

        private static string? DisplayName(params Claim[] claims)
        {
            var http = new DefaultHttpContext { User = new ClaimsPrincipal(new ClaimsIdentity(claims, "test")) };
            return new RuntimeIdentityResolver(new HttpContextAccessor { HttpContext = http }, Options.Create(new RuntimeSettings())).GetDisplayName();
        }

        [Fact]
        public void Display_name_falls_back_to_email_then_mobile()
        {
            Assert.Equal("Asha", DisplayName(new Claim("name", "Asha"), new Claim(ClaimTypes.MobilePhone, "9990000001")));
            Assert.Equal("a@b.in", DisplayName(new Claim(ClaimTypes.Email, "a@b.in"), new Claim(ClaimTypes.MobilePhone, "9990000001")));
            Assert.Equal("9990000001", DisplayName(new Claim(ClaimTypes.MobilePhone, "9990000001")));
            Assert.Null(DisplayName(new Claim(ClaimTypes.NameIdentifier, "2")));
        }
    }
}
