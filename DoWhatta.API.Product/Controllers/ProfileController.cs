using System.Security.Claims;
using DoWhatta.API.Product.Apps.Konnet.Features.Home;
using DoWhatta.API.Product.Data.Konnet.Repositories.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DoWhatta.API.Product.Controllers
{
    /// <summary>Who is signed in, for the app header: the name and the profile picture, when the account has them.</summary>
    [Authorize]
    [Route("api/product/profile")]
    [ApiController]
    public class ProfileController(IKonnetHomeService home) : ControllerBase
    {
        /// <summary>
        /// The caller's display name and the file id of their profile picture. A field partner has both from their record;
        /// anyone else (an Admin has no picture yet) gets nulls and the app shows their initials.
        /// </summary>
        [HttpGet("me")]
        public async Task<ProfileMe> Me(CancellationToken ct)
        {
            var partner = await home.FindFieldPartner(KonnetCaller.From(User), ct);
            if (partner is null) return new ProfileMe(null, null);
            return new ProfileMe(
                string.IsNullOrWhiteSpace(partner.FullName) ? null : partner.FullName,
                string.IsNullOrWhiteSpace(partner.ProfilePhoto) ? null : partner.ProfilePhoto);
        }

        public sealed record ProfileMe(string? DisplayName, string? PhotoFileId);
    }
}
