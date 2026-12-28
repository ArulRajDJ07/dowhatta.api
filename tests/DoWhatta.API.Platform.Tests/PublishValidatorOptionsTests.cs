using DoWhatta.API.Studio.Publishing.Models;
using DoWhatta.Platform.Entities;
using Xunit;

namespace DoWhatta.API.Platform.Tests
{
    /// <summary>A tile (a Button field) keeps its trend keys in OptionsJson. That is not a list of choices, so it must not be reported as invalid options.</summary>
    public class PublishValidatorOptionsTests
    {
        private static ApplicationContextSnapshotPayload With(PageFieldType type, string optionsJson) => new()
        {
            Product = new Product { Id = 1, Code = "T" },
            Features = { new ProductFeature { Id = 1, ProductId = 1, IsActive = true } },
            Pages = { new FeaturePage { Id = 1, ProductFeatureId = 1, Slug = "p", IsActive = true } },
            Sections = { new PageSection { Id = 1, FeaturePageId = 1, IsActive = true } },
            Fields = { new PageField { Id = 1, PageSectionId = 1, FieldName = "F", EntityFieldName = "F", FieldType = type, OptionsJson = optionsJson } },
        };

        private static IEnumerable<string> Codes(PageFieldType type, string options)
            => new DoWhatta.API.Studio.Publishing.Validation.PublishValidator().Validate(1, With(type, options)).Warnings.Select(w => w.Code);

        [Fact]
        public void A_tile_with_trend_keys_is_not_flagged()
            => Assert.DoesNotContain("FIELD_OPTIONS_INVALID", Codes(PageFieldType.Button, "{\"trend\":\"a.direction\",\"trendText\":\"a.change\"}"));

        [Fact]
        public void A_choice_field_with_an_options_object_that_has_no_source_is_still_flagged()
            => Assert.Contains("FIELD_OPTIONS_INVALID", Codes(PageFieldType.DropDown, "{\"trend\":\"a\"}"));
    }
}
