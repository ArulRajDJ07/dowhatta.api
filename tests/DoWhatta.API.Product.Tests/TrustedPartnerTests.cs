using System.Security.Claims;
using DoWhatta.API.Product.Apps.Konnet.Features.Home;
using DoWhatta.Platform.Entities;
using Xunit;

namespace DoWhatta.API.Product.Tests
{
    public class TrustedPartnerTests
    {
        [Fact]
        public void Everyone_starts_standard_and_new_apartments_default_to_approved_rows()
        {
            Assert.Equal(PartnerTypes.Standard, new FieldPartner().PartnerType);
            Assert.Equal(ApprovalStatuses.Approved, new Apartments().ApprovalStatus);
        }

        [Theory]
        [InlineData("Trusted", "Trusted")]
        [InlineData(" trusted ", "Trusted")]
        [InlineData("STANDARD", "Standard")]
        [InlineData("Admin", null)]
        [InlineData("", null)]
        [InlineData(null, null)]
        public void Only_standard_or_trusted_are_valid(string? input, string? expected) =>
            Assert.Equal(expected, PartnerTypes.Normalize(input));

        [Theory]
        [InlineData(false, "Standard", "Approved", true)]
        [InlineData(false, "Trusted", "Approved", false)]
        [InlineData(false, "Trusted", "Pending", true)]   // a Trusted partner an Admin has not approved yet is still held
        [InlineData(true, "Standard", "Approved", false)]
        public void Standard_partners_apartments_wait_for_an_admin(bool admin, string type, string status, bool needsApproval)
        {
            var caller = KonnetCaller.From(new ClaimsPrincipal(new ClaimsIdentity([new Claim(ClaimTypes.Role, admin ? KonnetCaller.Admin : KonnetCaller.FieldPartner), new Claim(ClaimTypes.MobilePhone, "9990000002")], "test")));
            Assert.Equal(needsApproval, global::ApartmentsController.NeedsApproval(caller, new FieldPartner { PartnerType = type, ApprovalStatus = status }));
        }
    }
}
