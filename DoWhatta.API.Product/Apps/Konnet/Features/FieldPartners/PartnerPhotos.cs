using System.Security.Claims;
using DoWhatta.API.Product.Apps.Konnet.Features.Home;
using DoWhatta.API.Product.Data.Konnet.Repositories.Interfaces;
using DoWhatta.API.Product.Services;

namespace DoWhatta.API.Product.Apps.Konnet.Features.FieldPartners
{
    /// <summary>
    /// A field partner's profile picture (<c>FieldPartner.ProfilePhoto</c>, a file id from <c>api/product/files</c>): what an
    /// Admin may attach when adding a partner, and who may open it. Documents (licence, Aadhaar, PAN, RC book) are never
    /// covered here: they keep the uploader-or-Admin rule of the files endpoint.
    /// </summary>
    public sealed class PartnerPhotos(FileStore files, IFieldPartnerRepository partners)
    {
        /// <summary>Null when <paramref name="fileId"/> may be saved as a partner's picture; else the message to show.</summary>
        public async Task<string?> Validate(ClaimsPrincipal user, string? fileId, CancellationToken ct)
        {
            if (string.IsNullOrWhiteSpace(fileId)) return null;
            if (!FileStore.IsFileId(fileId.Trim()) || !await files.IsUploadedBy(user, fileId.Trim(), ct)) return "Upload the photo again.";
            var file = await files.FindForCaller(user, fileId.Trim(), ct);
            return file is not null && file.ContentType.StartsWith("image/") ? null : "The profile photo must be a .jpg or .png picture.";
        }

        /// <summary>
        /// True when <paramref name="file"/> is an image that a live partner holds as their profile picture and the caller is
        /// that partner (same mobile number). Admins already open every file; nobody else gets a partner's picture here.
        /// </summary>
        public async Task<bool> CanView(ClaimsPrincipal user, StoredFile file, CancellationToken ct)
        {
            if (!FileStore.IsFileId(file.FileId) || !file.ContentType.StartsWith("image/")) return false;
            var caller = KonnetCaller.From(user);
            if (caller.Mobile is null) return false;
            return (await partners.FindAllAsync(p => !p.IsDeleted && p.ProfilePhoto == file.FileId, ct)).Any(p => caller.IsMine(p.MobileNumber));
        }
    }
}
