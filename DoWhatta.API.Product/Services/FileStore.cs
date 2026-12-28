using System.Text.Json;
using Azure;
using Azure.Identity;
using Azure.Storage.Blobs;
using Azure.Storage.Blobs.Models;
using DoWhatta.API.Product.Security;
using System.Security.Claims;

namespace DoWhatta.API.Product.Services
{
    /// <summary>What the upload endpoint recorded about a file (sidecar JSON next to the bytes).</summary>
    public sealed record StoredFile(string FileId, string Name, string ContentType, long Size, string? Owner, string? Mobile,
        string? Entity, string? Field, DateTime UploadedAt);

    /// <summary>
    /// Storage of uploaded files, one folder per organization. Default: disk under <c>Files:Root</c> (default <c>App_Data/files</c>).
    /// When <c>Files:BlobServiceUri</c> (e.g. https://account.blob.core.windows.net) is set, files go to a private Azure Blob container
    /// (<c>Files:BlobContainer</c>, default "files") as <c>{org}/{id}.bin</c> and <c>{org}/{id}.json</c>, signed in with the app's managed identity
    /// (or <c>Files:BlobConnectionString</c> for the local emulator). Nothing is ever served from blob storage directly.
    /// Shared by the upload endpoint and by saves that accept a file id (e.g. PATCH fieldpartner/me).
    /// </summary>
    public sealed class FileStore(IConfiguration config, IWebHostEnvironment env, IProductContextResolver context)
    {
        private BlobContainerClient? _container;
        private BlobContainerClient? Container => _container ??= CreateContainer(config);
        public bool UsesBlob => config["Files:BlobServiceUri"] is { Length: > 0 } || config["Files:BlobConnectionString"] is { Length: > 0 };

        private static BlobContainerClient? CreateContainer(IConfiguration config)
        {
            var name = config["Files:BlobContainer"] is { Length: > 0 } c ? c : "files";
            if (config["Files:BlobConnectionString"] is { Length: > 0 } cs) return new BlobContainerClient(cs, name);
            if (config["Files:BlobServiceUri"] is { Length: > 0 } uri)
                return new BlobServiceClient(new Uri(uri), new DefaultAzureCredential()).GetBlobContainerClient(name);
            return null;
        }

        private static string BlobName(long organizationId, string fileId, string ext) => $"{organizationId}/{fileId}.{ext}";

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
            if (Container is { } blobs)
            {
                try
                {
                    var res = await blobs.GetBlobClient(BlobName(organizationId, fileId, "json")).DownloadContentAsync(ct);
                    return JsonSerializer.Deserialize<StoredFile>(res.Value.Content.ToString());
                }
                catch (RequestFailedException e) when (e.Status == 404) { return null; }
            }
            var dir = FolderFor(organizationId);
            var meta = Path.Combine(dir, fileId + ".json");
            if (!File.Exists(meta) || !File.Exists(Path.Combine(dir, fileId + ".bin"))) return null;
            return JsonSerializer.Deserialize<StoredFile>(await File.ReadAllTextAsync(meta, ct));
        }

        /// <summary>Saves the bytes and the sidecar. Disk or blob, depending on settings.</summary>
        public async Task Save(long organizationId, StoredFile meta, Stream data, CancellationToken ct)
        {
            if (Container is { } blobs)
            {
                await blobs.CreateIfNotExistsAsync(PublicAccessType.None, cancellationToken: ct);
                await blobs.GetBlobClient(BlobName(organizationId, meta.FileId, "bin")).UploadAsync(data, overwrite: true, cancellationToken: ct);
                await blobs.GetBlobClient(BlobName(organizationId, meta.FileId, "json")).UploadAsync(BinaryData.FromString(JsonSerializer.Serialize(meta)), overwrite: true, cancellationToken: ct);
                return;
            }
            Directory.CreateDirectory(FolderFor(organizationId));
            await using (var target = File.Create(DataPath(organizationId, meta.FileId))) await data.CopyToAsync(target, ct);
            await File.WriteAllTextAsync(MetaPath(organizationId, meta.FileId), JsonSerializer.Serialize(meta), ct);
        }

        /// <summary>Opens the bytes of a file that <see cref="Find"/> returned.</summary>
        public async Task<Stream> OpenRead(long organizationId, string fileId, CancellationToken ct) =>
            Container is { } blobs
                ? await blobs.GetBlobClient(BlobName(organizationId, fileId, "bin")).OpenReadAsync(cancellationToken: ct)
                : File.OpenRead(DataPath(organizationId, fileId));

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
