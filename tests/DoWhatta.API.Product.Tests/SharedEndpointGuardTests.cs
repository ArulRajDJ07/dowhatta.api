using System.Text.Json.Nodes;
using DoWhatta.API.Product.Guard;
using DoWhatta.Platform.DTO.Runtime.Models;
using Xunit;

namespace DoWhatta.API.Product.Tests
{
    /// <summary>
    /// Konnet's field partner sign-up: four pages PATCH the same record (profile = vehicle + city, then vehicle, city and
    /// documents as single steps), as docs/konnet-onboarding-screens.sql publishes them.
    /// </summary>
    public class SharedEndpointGuardTests
    {
        private const string Url = "/api/product/fieldpartner/me";
        private static string Save => "{\"mode\":\"internal\",\"url\":\"" + Url + "\",\"httpMethod\":\"PATCH\",\"payloadSource\":\"page\"}";

        private static FieldDto F(string name, string label, string type, bool required) =>
            new() { EntityFieldName = name, Name = label, FieldType = type, IsRequired = required, IsVisible = true };

        private static PageDto P(string key, params FieldDto[] fields) =>
            new() { Key = key, Route = key, SaveConfigJson = Save, Sections = { new SectionDto { Fields = fields.ToList() } } };

        private static readonly FieldDto Vehicle = F("VehicleType", "Select vehicle", "RadioButton", true);
        private static readonly FieldDto City = F("City", "Select city", "RadioButton", true);

        private static List<EndpointRule> Rules(params PageDto[] pages) =>
            EndpointRules.Build(new ApplicationContextSnapshotDto { Features = { new FeatureDto { Key = "onboarding", Pages = pages.ToList() } } });

        // Declaration order as published: the old combined profile page first.
        private static List<EndpointRule> Konnet() => Rules(
            P("onboarding/profile", Vehicle, City),
            P("onboarding/vehicle", Vehicle),
            P("onboarding/city", City),
            P("onboarding/documents", F("PanCard", "PAN Card", "FileUpload", true), F("ProfilePhoto", "Upload Photo", "FileUpload", true)));

        private static Dictionary<string, List<string>> Check(List<EndpointRule> rules, string json) =>
            WriteGuardFilter.ValidateSave(EndpointRules.Match(rules, "PATCH", Url), (JsonObject)JsonNode.Parse(json)!).Errors;

        [Theory]
        [InlineData("{\"VehicleType\":\"Bike\"}")]                                  // vehicle step
        [InlineData("{\"City\":\"Chennai\"}")]                                      // city step
        [InlineData("{\"VehicleType\":\"Bike\",\"City\":\"Chennai\"}")]             // combined profile step
        [InlineData("{\"PanCard\":\"a.pdf\",\"ProfilePhoto\":\"b.png\"}")]          // documents step
        public void Every_signup_step_passes_in_order(string body) => Assert.Empty(Check(Konnet(), body));

        [Theory]
        [InlineData("{\"VehicleType\":\"\"}", "VehicleType")]
        [InlineData("{\"City\":\" \"}", "City")]
        [InlineData("{\"VehicleType\":\"\",\"City\":\"\"}", "VehicleType")]
        [InlineData("{\"PanCard\":\"a.pdf\"}", "ProfilePhoto")]
        [InlineData("{\"ProfilePhoto\":\"b.png\"}", "PanCard")]
        public void A_step_is_never_waived_its_own_required_fields(string body, string missing)
            => Assert.Contains(missing, Check(Konnet(), body).Keys);

        [Fact]
        public void Documents_error_names_the_documents_not_vehicle_and_city()
        {
            var errors = Check(Konnet(), "{\"PanCard\":\"a.pdf\"}");
            Assert.Equal(["ProfilePhoto"], errors.Keys);
            Assert.Equal("Upload photo", errors["ProfilePhoto"][0]);
        }

        [Fact]
        public void Fields_of_another_step_cannot_ride_along_on_a_small_step()
        {
            // Satisfying the vehicle step does not excuse a half-filled documents step in the same body ...
            Assert.Contains("PanCard", Check(Konnet(), "{\"VehicleType\":\"Bike\",\"ProfilePhoto\":\"b.png\"}").Keys);
            // ... and a mixed body must satisfy every page it touches.
            Assert.Empty(Check(Konnet(), "{\"VehicleType\":\"Bike\",\"PanCard\":\"a.pdf\",\"ProfilePhoto\":\"b.png\"}"));
            // A body with only unknown keys is checked against the first page, as before.
            Assert.Equal(["VehicleType", "City"], Check(Konnet(), "{\"Other\":1}").Keys);
        }

        [Fact]
        public void Order_of_declaration_does_not_matter()
        {
            var reversed = Rules(P("onboarding/city", City), P("onboarding/vehicle", Vehicle), P("onboarding/profile", Vehicle, City));
            Assert.Empty(Check(reversed, "{\"VehicleType\":\"Bike\"}"));
            Assert.Empty(Check(reversed, "{\"City\":\"Chennai\"}"));
            Assert.Contains("City", Check(Rules(P("onboarding/profile", Vehicle, City)), "{\"VehicleType\":\"Bike\"}").Keys);
        }

        [Fact]
        public void A_single_page_endpoint_behaves_as_before()
        {
            var rules = Rules(P("onboarding/profile", Vehicle, City));
            Assert.Empty(Check(rules, "{\"VehicleType\":\"Bike\",\"City\":\"Chennai\"}"));
            Assert.Equal(["City"], Check(rules, "{\"VehicleType\":\"Bike\"}").Keys);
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
