using System.Security.Claims;
using DoWhatta.API.Product.Apps.Konnet.Features.Home;
using DoWhatta.API.Product.Data.Konnet.Repositories.Interfaces;
using DoWhatta.API.Product.Services;

namespace DoWhatta.API.Product.Apps.Konnet.Features.Apartmentss
{
    /// <summary>
    /// Apartment photos: which uploaded files an apartment may hold, and who may open them. Photos are stored on
    /// <c>Apartments.Photos</c> as comma-separated file ids from <c>api/product/files</c>.
    /// </summary>
    public sealed class ApartmentPhotos(FileStore files, IApartmentsRepository apartments, IKonnetHomeService home)
    {
        public const string Entity = "Apartments";
        public const string Field = "Photos";
        public const int MaxPhotos = 10;

        public static List<string> Split(string? photos) =>
            (photos ?? string.Empty).Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).Distinct(StringComparer.OrdinalIgnoreCase).ToList();

        /// <summary>
        /// Null when <paramref name="photos"/> may be saved; else the message to show. Each id must be a photo the caller
        /// uploaded for an apartment, or one the apartment already holds (<paramref name="current"/>).
        /// </summary>
        public async Task<string?> Validate(ClaimsPrincipal user, string? photos, string? current, CancellationToken ct)
        {
            var ids = Split(photos);
            if (ids.Count == 0) return null;
            if (ids.Count > MaxPhotos) return $"Add at most {MaxPhotos} photos.";
            var already = Split(current).ToHashSet(StringComparer.OrdinalIgnoreCase);
            foreach (var id in ids)
            {
                if (!FileStore.IsFileId(id)) return "Upload the photo again.";
                if (already.Contains(id)) continue;
                if (!await files.IsUploadedBy(user, id, ct)) return "Upload the photo again.";
                var file = await files.FindForCaller(user, id, ct);
                if (file is null || !file.ContentType.StartsWith("image/") ||
                    !string.Equals(file.Entity, Entity, StringComparison.OrdinalIgnoreCase) ||
                    !string.Equals(file.Field, Field, StringComparison.OrdinalIgnoreCase))
                    return "Photos must be .jpg or .png pictures uploaded for an apartment.";
            }
            return null;
        }

        /// <summary>
        /// True when <paramref name="fileId"/> is an image uploaded as an apartment photo that a live apartment of the
        /// caller's organization holds, and the caller may see that apartment: it is theirs, or it is listed for booking.
        /// Nothing else becomes readable: licences, PAN cards and other uploads keep the uploader-or-Admin rule.
        /// </summary>
        public async Task<bool> CanView(ClaimsPrincipal user, StoredFile file, CancellationToken ct)
        {
            if (!FileStore.IsFileId(file.FileId) || !file.ContentType.StartsWith("image/") ||
                !string.Equals(file.Entity, Entity, StringComparison.OrdinalIgnoreCase) ||
                !string.Equals(file.Field, Field, StringComparison.OrdinalIgnoreCase)) return false;

            var holders = (await apartments.FindAllAsync(a => !a.IsDeleted && a.Photos != null && a.Photos.Contains(file.FileId), ct))
                .Where(a => Split(a.Photos).Contains(file.FileId, StringComparer.OrdinalIgnoreCase)).ToList();
            if (holders.Count == 0) return false;

            var caller = KonnetCaller.From(user);
            var partner = await home.FindFieldPartner(caller, ct);
            if (holders.Any(a => caller.IsMine(a.ContactNumber) || (partner is not null && a.FieldPartnerID == partner.Id))) return true;

            var listed = (await home.ListedApartments(ct)).Select(a => a.Id).ToHashSet();
            return holders.Any(a => listed.Contains(a.Id));
        }
    }
}
