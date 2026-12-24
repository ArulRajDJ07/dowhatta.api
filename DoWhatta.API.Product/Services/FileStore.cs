using System.Text.Json;
using DoWhatta.API.Product.Security;
using System.Security.Claims;

namespace DoWhatta.API.Product.Services
{
    /// <summary>What the upload endpoint recorded about a file (sidecar JSON next to the bytes).</summary>
    public sealed record StoredFile(string FileId, string Name, string ContentType, long Size, string? Owner, string? Mobile,
        string? Entity, string? Field, DateTime UploadedAt);

    /// <summary>
    /// Disk storage of uploaded files, one folder per organization under <c>Files:Root</c> (default <c>App_Data/files</c>).
    /// Shared by the upload endpoint and by saves that accept a file id (e.g. PATCH fieldpartner/me).
    /// </summary>
    public sealed class FileStore(IConfiguration config, IWebHostEnvironment env, IProductContextResolver context)
    {
        public static bool IsFileId(string? id) => id is { Length: 32 } && id.All(Uri.IsHexDigit);

        public string FolderFor(long organizationId) =>
            Path.Combine(config["Files:Root"] is { Length: > 0 } root
                ? (Path.IsPathRooted(root) ? root : Path.Combine(env.ContentRootPath, root))
                : Path.Combine(env.ContentRootPath, "App_Data", "files"),
                organizationId.ToString());

        /// <summary>Who owns a file the caller uploads: the user id of the token, else the mobile number.</summary>
        public string? OwnerOf(ClaimsPrincipal user) => context.ResolvePlatformUserId(user) ?? user.FindFirstValue(ClaimTypes.MobilePhone);

        public async Task<StoredFile?> Find(long organizationId, string fileId, CancellationToken ct)
        {
            if (!IsFileId(fileId)) return null;
            var dir = FolderFor(organizationId);
            var meta = Path.Combine(dir, fileId + ".json");
            if (!File.Exists(meta) || !File.Exists(Path.Combine(dir, fileId + ".bin"))) return null;
            return JsonSerializer.Deserialize<StoredFile>(await File.ReadAllTextAsync(meta, ct));
        }

        public string DataPath(long organizationId, string fileId) => Path.Combine(FolderFor(organizationId), fileId + ".bin");
        public string MetaPath(long organizationId, string fileId) => Path.Combine(FolderFor(organizationId), fileId + ".json");

        /// <summary>The file with this id in the caller's organization, or null.</summary>
        public Task<StoredFile?> FindForCaller(ClaimsPrincipal user, string fileId, CancellationToken ct) =>
            Find(context.ResolveOrganizationId(user), fileId, ct);

        /// <summary>True when <paramref name="fileId"/> is a file of the caller's organization that the caller uploaded.</summary>
        public async Task<bool> IsUploadedBy(ClaimsPrincipal user, string fileId, CancellationToken ct)
        {
            var file = await Find(context.ResolveOrganizationId(user), fileId, ct);
            return file is not null && OwnerOf(user) is { } me && me == file.Owner;
        }
    }
}
