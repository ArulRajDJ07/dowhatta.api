using System.Text.Json;
using DoWhatta.Platform.DTO.Runtime.Metadata;
using DoWhatta.Platform.DTO.Runtime.Models;
using Xunit;

namespace DoWhatta.API.Product.Tests
{
    /// <summary>Product-wide shell settings travel from Product.WorkflowJson "app" to the snapshot's "appSettings", and are absent when not set.</summary>
    public class AppSettingsTests
    {
        private static readonly JsonSerializerOptions Web = new(JsonSerializerDefaults.Web);

        [Fact]
        public void The_app_object_becomes_the_settings_with_values_as_written()
        {
            var s = ProductRuntimeConfig.AppSettings("""{"roleLandingRoutes":{"Admin":"home/admin"},"app":{"footerLabels":false,"theme":"dark","columns":4}}""")!;
            Assert.False(s["footerLabels"].GetBoolean());
            Assert.Equal("dark", s["theme"].GetString());
            Assert.Equal(4, s["columns"].GetInt32());
            Assert.Equal(3, s.Count);
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("not json")]
        [InlineData("[]")]
        [InlineData("""{"stage":"x"}""")]
        [InlineData("""{"app":{}}""")]
        [InlineData("""{"app":"text"}""")]
        public void No_usable_app_object_gives_no_settings(string? json) => Assert.Null(ProductRuntimeConfig.AppSettings(json));

        [Fact]
        public void Landing_routes_still_read_beside_the_app_object()
        {
            var routes = ProductRuntimeConfig.RoleLandingRoutes("""{"app":{"footerLabels":false},"roleLandingRoutes":{"Admin":"home/admin"}}""");
            Assert.Equal("home/admin", routes["Admin"]);
        }

        [Fact]
        public void The_snapshot_carries_appSettings_only_when_set_and_old_snapshots_still_read()
        {
            var with = new ApplicationContextSnapshotDto { AppSettings = ProductRuntimeConfig.AppSettings("""{"app":{"footerLabels":false}}""") };
            var json = JsonSerializer.Serialize(with, Web);
            Assert.Contains("\"appSettings\":{\"footerLabels\":false}", json);
            Assert.False(JsonSerializer.Deserialize<ApplicationContextSnapshotDto>(json, Web)!.AppSettings!["footerLabels"].GetBoolean());

            Assert.DoesNotContain("appSettings", JsonSerializer.Serialize(new ApplicationContextSnapshotDto(), Web));
            Assert.Null(JsonSerializer.Deserialize<ApplicationContextSnapshotDto>("""{"productName":"Konnet","landingRoute":"home"}""", Web)!.AppSettings);
        }
    }
}
