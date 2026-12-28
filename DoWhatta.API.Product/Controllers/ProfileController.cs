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
            var own = await FindAdminProfile(caller, ct);   // the saved name (any role without a partner record) and the Admin's picture
            var adminPhoto = caller.IsAdmin ? own?.ProfilePhoto : null;
            if (partner is null) return new ProfileMe(string.IsNullOrWhiteSpace(own?.DisplayName) ? null : own.DisplayName, string.IsNullOrWhiteSpace(adminPhoto) ? null : adminPhoto);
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

        /// <summary>
        /// One save for the My profile page: the name and, for an Admin, the picture (an empty value clears it). Anyone else
        /// sends the name only; a picture id from them is refused. A field partner changes their name on their own record.
        /// </summary>
        [HttpPut("me")]
        public async Task<ActionResult<ProfileMe>> Save([FromBody] ProfileRequest request, CancellationToken ct)
        {
            var caller = KonnetCaller.From(User);
            if (caller.Mobile is null) return Problem("Sign in with your mobile number (OTP) first.", statusCode: StatusCodes.Status403Forbidden, title: "Forbidden");
            var photoId = string.IsNullOrWhiteSpace(request.PhotoFileId) ? null : request.PhotoFileId.Trim();
            if (photoId is not null && !caller.IsAdmin) return Problem("Only an Admin sets a profile photo here.", statusCode: StatusCodes.Status403Forbidden, title: "Forbidden");
            if (await home.FindFieldPartner(caller, ct) is not null)
                return Problem("A field partner changes their name and photo on their profile.", statusCode: StatusCodes.Status403Forbidden, title: "Forbidden");
            var name = string.IsNullOrWhiteSpace(request.DisplayName) ? null : request.DisplayName.Trim();
            if (name is { Length: > 100 })
                return ValidationProblem(new ValidationProblemDetails(new Dictionary<string, string[]> { ["displayName"] = ["Use 100 characters or fewer."] }) { Status = 400 });
            if (caller.IsAdmin && await photos.Validate(User, photoId, ct) is { } why)
                return ValidationProblem(new ValidationProblemDetails(new Dictionary<string, string[]> { ["photoFileId"] = [why] }) { Status = 400 });

            var row = await FindAdminProfile(caller, ct);
            if (row is null) await adminProfiles.AddAsync(new AdminProfile { MobileKey = caller.Mobile, DisplayName = name, ProfilePhoto = caller.IsAdmin ? photoId : null }, ct);
            else
            {
                row = await adminProfiles.FindByIdAsync(row.Id, ct);
                row.DisplayName = name;
                if (caller.IsAdmin) row.ProfilePhoto = photoId;
                await adminProfiles.UpdateAsync(row, ct);
            }
            return await Me(ct);
        }

        /// <summary>
        /// Saves (or, with an empty name, clears) the signed-in person's name for the app header. For an Admin, Apartment Partner or
        /// Brand Partner; a field partner changes theirs on their record (PATCH fieldpartner/me). Needs the mobile number sign-in.
        /// </summary>
        [HttpPut("me/name")]
        public async Task<ActionResult<ProfileMe>> SetName([FromBody] NameRequest request, CancellationToken ct)
        {
            var caller = KonnetCaller.From(User);
            if (caller.Mobile is null) return Problem("Sign in with your mobile number (OTP) first.", statusCode: StatusCodes.Status403Forbidden, title: "Forbidden");
            if (await home.FindFieldPartner(caller, ct) is not null)
                return Problem("A field partner changes their name on their profile.", statusCode: StatusCodes.Status403Forbidden, title: "Forbidden");

            var name = string.IsNullOrWhiteSpace(request.DisplayName) ? null : request.DisplayName.Trim();
            if (name is { Length: > 100 })
                return ValidationProblem(new ValidationProblemDetails(new Dictionary<string, string[]> { ["displayName"] = ["Use 100 characters or fewer."] }) { Status = 400 });

            var row = await FindAdminProfile(caller, ct);
            if (row is null) await adminProfiles.AddAsync(new AdminProfile { MobileKey = caller.Mobile, DisplayName = name }, ct);
            else
            {
                row = await adminProfiles.FindByIdAsync(row.Id, ct);
                row.DisplayName = name;
                await adminProfiles.UpdateAsync(row, ct);
            }
            return await Me(ct);
        }

        private async Task<AdminProfile?> FindAdminProfile(KonnetCaller caller, CancellationToken ct) =>
            caller.Mobile is null ? null : (await adminProfiles.FindAllAsync(a => a.MobileKey == caller.Mobile, ct)).FirstOrDefault();

        public sealed class ProfileRequest { public string? DisplayName { get; set; } public string? PhotoFileId { get; set; } }

        public sealed class NameRequest { public string? DisplayName { get; set; } }

        public sealed class PhotoRequest { public string? PhotoFileId { get; set; } }

        public sealed record ProfileMe(string? DisplayName, string? PhotoFileId);
    }
}
