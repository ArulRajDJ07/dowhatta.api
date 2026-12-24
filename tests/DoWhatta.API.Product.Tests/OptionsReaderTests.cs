using DoWhatta.Platform.DTO.Runtime.Metadata;
using Xunit;

namespace DoWhatta.API.Product.Tests
{
    public class OptionsReaderTests
    {
        [Fact]
        public void Choice_extras_pass_through()
        {
            var read = FieldOptionsReader.Read("[{\"value\":\"Bike\",\"text\":\"Bike\",\"description\":\"Driving license required\",\"icon\":\"fa fa-motorcycle\"},{\"value\":\"Other\",\"text\":\"Other\",\"freeText\":true,\"placeholder\":\"Enter your city\"},\"Plain\"]");
            Assert.Null(read.Problem);
            Assert.Equal("Driving license required", read.Options![0].Description);
            Assert.Equal("fa fa-motorcycle", read.Options[0].Icon);
            Assert.Null(read.Options[0].FreeText);
            Assert.True(read.Options[1].FreeText);
            Assert.Equal("Enter your city", read.Options[1].Placeholder);
            Assert.Null(read.Options[2].Icon);
        }

        [Fact]
        public void File_field_look_is_not_a_problem_but_a_bare_object_still_is()
        {
            var look = FieldOptionsReader.Read("{\"icon\":\"fa fa-camera\",\"accept\":\"image/*\",\"hint\":\"Clear photo required\"}");
            Assert.Null(look.Problem); Assert.Null(look.Options); Assert.Null(look.Source);
            Assert.NotNull(FieldOptionsReader.Read("{\"foo\":1}").Problem);
        }
    }
}
