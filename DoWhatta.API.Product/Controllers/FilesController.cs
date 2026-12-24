using System.Security.Claims;
using System.Text.Json;
using DoWhatta.API.Product.Apps.Konnet.Features.Apartmentss;
using DoWhatta.API.Product.Apps.Konnet.Features.FieldPartners;
using DoWhatta.API.Product.Apps.Konnet.Features.Home;
using DoWhatta.API.Product.Security;
using DoWhatta.API.Product.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DoWhatta.API.Product.Controllers
{
    /// <summary>
    /// File uploads for any product (photos, identity documents). A page field stores the returned <c>fileId</c>.
    /// Files live on disk under <c>Files:Root</c> (default <c>App_Data/files</c>), one folder per organization, with a
    /// small JSON sidecar that records who uploaded the file. No database table is involved.
    /// A file can be read back only by the user who uploaded it or by an Admin, because these are often identity documents.
    /// Two exceptions: an apartment photo (entity Apartments, field Photos) of an apartment that is the caller's or is listed for booking, and a field partner's own profile picture (opened by that partner; Admins open every file).
    /// </summary>
    [Authorize]
    [Route("api/product/files")]
    [ApiController]
    public class FilesController(IConfiguration config, FileStore store, IProductContextResolver context, ApartmentPhotos apartmentPhotos, PartnerPhotos partnerPhotos) : ControllerBase
    {
        public const long DefaultMaxBytes = 5 * 1024 * 1024;

        private static readonly Dictionary<string, string> TypeByExtension = new(StringComparer.OrdinalIgnoreCase)
        {
            [".jpg"] = "image/jpeg", [".jpeg"] = "image/jpeg", [".png"] = "image/png", [".pdf"] = "application/pdf"
        };

        /// <param name="file">The file (form field "file").</param>
        /// <param name="entity">Optional: entity the file belongs to, e.g. PartnerTask.</param>
        /// <param name="field">Optional: field it fills, e.g. ProfilePhoto.</param>
        [HttpPost]
        [RequestSizeLimit(DefaultMaxBytes + 64 * 1024)]
        [Consumes("multipart/form-data")]
        public async Task<ActionResult<UploadedFile>> Upload(IFormFile? file, [FromForm] string? entity, [FromForm] string? field, CancellationToken ct)
        {
            if (file is null || file.Length == 0) return Bad("Choose a file to upload (form field \"file\").");

            var maxBytes = config.GetValue<long?>("Files:MaxBytes") ?? DefaultMaxBytes;
            if (file.Length > maxBytes) return Bad($"The file is larger than {maxBytes / (1024 * 1024)} MB.");

            var name = Path.GetFileName(file.FileName ?? string.Empty);
            var ext = Path.GetExtension(name);
            if (!TypeByExtension.TryGetValue(ext, out var contentType))
                return Bad("Only .jpg, .jpeg, .png and .pdf files are accepted.");
            if (!string.IsNullOrEmpty(file.ContentType) && !string.Equals(Normalize(file.ContentType), contentType, StringComparison.OrdinalIgnoreCase))
                return Bad($"The file type {file.ContentType} does not match its extension {ext}.");

            var fileId = Guid.NewGuid().ToString("N");
            var dir = store.FolderFor(context.ResolveOrganizationId(User));
            Directory.CreateDirectory(dir);

            // Copy to disk, then check the first bytes really are what the extension says.
            var dataPath = Path.Combine(dir, fileId + ".bin");
            await using (var target = System.IO.File.Create(dataPath))
                await file.CopyToAsync(target, ct);
            if (!LooksLike(contentType, dataPath))
            {
                System.IO.File.Delete(dataPath);
                return Bad($"The file content is not a valid {ext} file.");
            }

            var meta = new StoredFile(fileId, name, contentType, file.Length, store.OwnerOf(User), KonnetCaller.From(User).Mobile,
                Clean(entity), Clean(field), DateTime.UtcNow);
            await System.IO.File.WriteAllTextAsync(Path.Combine(dir, fileId + ".json"), JsonSerializer.Serialize(meta), ct);

            return Created($"/api/product/files/{fileId}", new UploadedFile(fileId, name, contentType, file.Length, $"/api/product/files/{fileId}"));
        }

        [HttpGet("{fileId}")]
        public async Task<IActionResult> Download(string fileId, CancellationToken ct)
        {
            var orgId = context.ResolveOrganizationId(User);
            var meta = await store.Find(orgId, fileId, ct);
            if (meta is null) return NotFound();
            var dataPath = store.DataPath(orgId, fileId);

            var isOwner = store.OwnerOf(User) is { } me && me == meta.Owner;
            if (!isOwner && !KonnetCaller.From(User).IsAdmin && !await apartmentPhotos.CanView(User, meta, ct) && !await partnerPhotos.CanView(User, meta, ct))
                return Problem("You can open only files you uploaded.", statusCode: StatusCodes.Status403Forbidden, title: "Forbidden");

            Response.Headers["X-Content-Type-Options"] = "nosniff";
            Response.Headers["Cache-Control"] = "private, max-age=300";
            return PhysicalFile(dataPath, meta.ContentType, meta.Name);
        }

        private static string Normalize(string contentType) => contentType.Split(';')[0].Trim().Replace("image/jpg", "image/jpeg");

        private static string? Clean(string? v) => string.IsNullOrWhiteSpace(v) ? null : v.Trim()[..Math.Min(v.Trim().Length, 64)];

        private static bool LooksLike(string contentType, string path)
        {
            Span<byte> head = stackalloc byte[8];
            using var s = System.IO.File.OpenRead(path);
            var n = s.Read(head);
            head = head[..n];
            return contentType switch
            {
                "image/jpeg" => head.Length >= 3 && head[0] == 0xFF && head[1] == 0xD8 && head[2] == 0xFF,
                "image/png" => head.Length >= 8 && head.SequenceEqual(new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A }),
                "application/pdf" => head.Length >= 4 && head[0] == '%' && head[1] == 'P' && head[2] == 'D' && head[3] == 'F',
                _ => false
            };
        }

        private ObjectResult Bad(string detail) => Problem(detail, statusCode: StatusCodes.Status400BadRequest, title: "Bad Request");

        public sealed record UploadedFile(string FileId, string Name, string ContentType, long Size, string Url);
    }
}
