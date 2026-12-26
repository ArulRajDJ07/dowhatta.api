using System.Text.Json.Nodes;
using DoWhatta.API.Product.Guard;
using DoWhatta.Platform.DTO.Runtime.Models;
using Xunit;

namespace DoWhatta.API.Product.Tests
{
    public class SharedEndpointGuardTests
    {
        private static FieldDto F(string name, string label, string type, bool required) =>
            new() { EntityFieldName = name, Name = label, FieldType = type, IsRequired = required, IsVisible = true };

        // Two sign-up steps that PATCH the same record, as the profile and documents pages of a published product do.
        private static readonly EndpointRule Profile = new("PATCH", new System.Text.RegularExpressions.Regex(".*"), "onboarding/profile", true,
            [F("VehicleType", "Select vehicle", "RadioButton", true), F("City", "Select city", "RadioButton", true)]);
        private static readonly EndpointRule Documents = new("PATCH", new System.Text.RegularExpressions.Regex(".*"), "onboarding/documents", true,
            [F("PanCard", "PAN Card", "FileUpload", true), F("Photo", "Upload Photo", "FileUpload", true)]);

        [Fact]
        public void Body_of_the_second_step_is_checked_against_the_second_step()
        {
            var body = new JsonObject { ["PanCard"] = "a.pdf", ["Photo"] = "b.png" };
            var page = WriteGuardFilter.PickSavePage([Profile, Documents], body);
            Assert.Equal("onboarding/documents", page!.PageKey);
            Assert.Empty(FieldValidator.Validate(page.Fields, body));
        }

        [Fact]
        public void Body_of_the_first_step_still_needs_its_required_fields()
        {
            var body = new JsonObject { ["VehicleType"] = "Bike" };
            var page = WriteGuardFilter.PickSavePage([Profile, Documents], body);
            Assert.Equal("onboarding/profile", page!.PageKey);
            Assert.Contains("City", FieldValidator.Validate(page.Fields, body).Keys);
        }

        [Fact]
        public void A_single_page_or_an_unrelated_body_keeps_the_first_page()
        {
            Assert.Equal("onboarding/profile", WriteGuardFilter.PickSavePage([Profile, Documents], new JsonObject { ["Other"] = 1 })!.PageKey);
            Assert.Equal("onboarding/documents", WriteGuardFilter.PickSavePage([Documents], new JsonObject())!.PageKey);
        }

        [Theory]
        [InlineData("RadioButton", "Select vehicle", "Select vehicle")]
        [InlineData("DropDown", "City", "Select city")]
        [InlineData("FileUpload", "PAN Card", "Upload pan card")]
        [InlineData("TextBox", "Title", "Enter title")]
        [InlineData("TextBox", "Enter code", "Enter code")]
        public void Required_message_reads_naturally(string type, string label, string expected)
        {
            var errors = FieldValidator.Validate([F("X", label, type, true)], new JsonObject());
            Assert.Equal(expected, errors["X"][0]);
        }
    }
}
