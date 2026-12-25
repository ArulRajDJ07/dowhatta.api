using System.Security.Claims;
using DoWhatta.API.Product.Apps.Konnet.Features.Home;
using Xunit;

namespace DoWhatta.API.Product.Tests
{
    /// <summary>The Add Apartment form's starting values: the caller's own number only when they have no field partner profile.</summary>
    public class ApartmentDraftTests
    {
        private static KonnetCaller Caller(string role, string? mobile = "+91 98765 43210")
        {
            var claims = new List<Claim> { new(ClaimTypes.Role, role) };
            if (mobile is not null) claims.Add(new Claim(ClaimTypes.MobilePhone, mobile));
            return KonnetCaller.From(new ClaimsPrincipal(new ClaimsIdentity(claims, "test")));
        }

        [Fact]
        public void A_field_partner_with_no_profile_gets_their_number_and_a_profile_warning()
        {
            var draft = ApartmentDraft.For(Caller(KonnetCaller.FieldPartner), hasProfile: false);
            Assert.Equal("9876543210", draft.ContactNumber);
            Assert.Equal(ApartmentDraft.MissingProfileNotice, draft.ProfileNotice);
        }

        [Fact]
        public void An_apartment_partner_gets_their_number_but_no_profile_warning()
        {
            var draft = ApartmentDraft.For(Caller(KonnetCaller.ApartmentPartner), hasProfile: false);
            Assert.Equal("9876543210", draft.ContactNumber);
            Assert.Null(draft.ProfileNotice);
        }

        [Fact]
        public void A_field_partner_with_a_profile_starts_empty()
            => Assert.Equal(new ApartmentDraft(null, null), ApartmentDraft.For(Caller(KonnetCaller.FieldPartner), hasProfile: true));

        [Fact]
        public void Admin_and_callers_without_a_number_start_empty()
        {
            Assert.Equal(new ApartmentDraft(null, null), ApartmentDraft.For(Caller(KonnetCaller.Admin), hasProfile: false));
            Assert.Equal(new ApartmentDraft(null, null), ApartmentDraft.For(Caller(KonnetCaller.FieldPartner, mobile: null), hasProfile: false));
        }
    }
}
