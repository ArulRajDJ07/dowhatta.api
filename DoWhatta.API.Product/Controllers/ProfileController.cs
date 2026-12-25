using System.Security.Claims;
using DoWhatta.API.Product.Apps.Konnet.Features.FieldPartners;
using DoWhatta.API.Product.Apps.Konnet.Features.Home;
using DoWhatta.API.Product.Data.Konnet.Repositories.Interfaces;
using DoWhatta.Platform.Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DoWhatta.API.Product.Controllers
{
    /// <summary>Who is signed in, for the app header: the name and the profile picture, when the account has them.</summary>
    [Authorize]
    [Route("api/product/profile")]
    [ApiController]
    public class ProfileController(IKonnetHomeService home, IAdminProfileRepository adminProfiles, PartnerPhotos photos) : ControllerBase
    {
        /// <summary>
        /// The caller's display name and the file id of their profile picture. A field partner has both from their record;
        /// an Admin has the picture they set with PUT me/photo (kept by mobile number); anyone else gets nulls and the app shows their initials.
        /// </summary>
        [HttpGet("me")]
        public async Task<ProfileMe> Me(CancellationToken ct)
        {
            var partner = await home.FindFieldPartner(KonnetCaller.From(User), ct);
            var caller = KonnetCaller.From(User);
            var adminPhoto = caller.IsAdmin ? (await FindAdminProfile(caller, ct))?.ProfilePhoto : null;
            if (partner is null) return new ProfileMe(null, string.IsNullOrWhiteSpace(adminPhoto) ? null : adminPhoto);
            return new ProfileMe(
                string.IsNullOrWhiteSpace(partner.FullName) ? null : partner.FullName,
                !string.IsNullOrWhiteSpace(partner.ProfilePhoto) ? partner.ProfilePhoto : string.IsNullOrWhiteSpace(adminPhoto) ? null : adminPhoto);
        }

        /// <summary>
        /// Sets (or, with an empty photoFileId, clears) the signed-in Admin's profile picture. The id is a file the caller
        /// uploaded through api/product/files and must be an image. Admin only; a field partner changes theirs through PATCH fieldpartner/me.
        /// </summary>
        [HttpPut("me/photo")]
        public async Task<ActionResult<ProfileMe>> SetPhoto([FromBody] PhotoRequest request, CancellationToken ct)
        {
            var caller = KonnetCaller.From(User);
            if (!caller.IsAdmin) return Problem("Only an Admin sets a profile photo here.", statusCode: StatusCodes.Status403Forbidden, title: "Forbidden");
            if (caller.Mobile is null) return Problem("Sign in with your mobile number (OTP) first.", statusCode: StatusCodes.Status403Forbidden, title: "Forbidden");

            var fileId = string.IsNullOrWhiteSpace(request.PhotoFileId) ? null : request.PhotoFileId.Trim();
            if (await photos.Validate(User, fileId, ct) is { } why)
                return ValidationProblem(new ValidationProblemDetails(new Dictionary<string, string[]> { ["photoFileId"] = [why] }) { Status = 400 });

            var row = await FindAdminProfile(caller, ct);
            if (row is null) await adminProfiles.AddAsync(new AdminProfile { MobileKey = caller.Mobile, ProfilePhoto = fileId }, ct);
            else
            {
                row = await adminProfiles.FindByIdAsync(row.Id, ct);
                row.ProfilePhoto = fileId;
                await adminProfiles.UpdateAsync(row, ct);
            }
            return await Me(ct);
        }

        private async Task<AdminProfile?> FindAdminProfile(KonnetCaller caller, CancellationToken ct) =>
            caller.Mobile is null ? null : (await adminProfiles.FindAllAsync(a => a.MobileKey == caller.Mobile, ct)).FirstOrDefault();

        public sealed class PhotoRequest { public string? PhotoFileId { get; set; } }

        public sealed record ProfileMe(string? DisplayName, string? PhotoFileId);
    }
}
