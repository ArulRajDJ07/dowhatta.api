using System.ComponentModel.DataAnnotations;
using System.Text.RegularExpressions;
using DoWhatta.API.Data.Repositories.Interface;
using DoWhatta.Platform.Core.DependencyInjection;
using DoWhatta.Platform.Entities;

namespace DoWhatta.API.Studio.Roles
{
    public sealed record RoleAccessItem(int FeatureId, int? PageId, bool CanEdit);

    public sealed record ProductRoleResponse(int RoleId, int ProductId, string RoleKey, string Name, string? Description, int DisplayOrder, List<RoleAccessItem> Access);

    public sealed class ProductRoleRequest
    {
        /// <summary>Letters, digits, '_' or '-', starting with a letter, e.g. "FieldPartner". Carried in tokens and snapshots.</summary>
        [Required, MaxLength(100)] public string RoleKey { get; set; } = string.Empty;
        [Required, MaxLength(200)] public string Name { get; set; } = string.Empty;
        [MaxLength(1000)] public string? Description { get; set; }
        public int DisplayOrder { get; set; }
        /// <summary>Optional. When given, replaces the role's access; when null, access is left as it is.</summary>
        public List<RoleAccessItem>? Access { get; set; }
    }

    public interface IProductRoleService
    {
        Task<List<ProductRoleResponse>> List(int productId, CancellationToken ct = default);
        Task<ProductRoleResponse> Get(int productId, int roleId, CancellationToken ct = default);
        Task<ProductRoleResponse> Create(int productId, ProductRoleRequest request, CancellationToken ct = default);
        Task<ProductRoleResponse> Update(int productId, int roleId, ProductRoleRequest request, CancellationToken ct = default);
        Task<ProductRoleResponse> SetAccess(int productId, int roleId, List<RoleAccessItem> access, CancellationToken ct = default);
        Task Delete(int productId, int roleId, CancellationToken ct = default);
    }

    /// <summary>
    /// Studio management of a product's roles and the features and pages each role may open. Changes reach the
    /// runtime with the next publish. Missing products or roles throw <see cref="KeyNotFoundException"/> (404);
    /// bad keys, duplicate keys or access to another product's features throw <see cref="ValidationException"/> (400).
    /// </summary>
    public sealed partial class ProductRoleService(
        IProductRoleRepository roles,
        IProductRepository products,
        IProductFeatureRepository features,
        IFeaturePageRepository pages) : IProductRoleService, IscopedService
    {
        [GeneratedRegex("^[A-Za-z][A-Za-z0-9_-]*$")]
        private static partial Regex RoleKeyPattern();

        public async Task<List<ProductRoleResponse>> List(int productId, CancellationToken ct = default)
        {
            await EnsureProduct(productId, ct);
            var list = await roles.ListByProduct(productId, ct);
            var access = (await roles.ListAccess(list.Select(r => r.Id).ToList(), ct)).ToLookup(a => a.ProductRoleId);
            return list.Select(r => ToResponse(r, access[r.Id])).ToList();
        }

        public async Task<ProductRoleResponse> Get(int productId, int roleId, CancellationToken ct = default)
        {
            var role = await FindRole(productId, roleId, ct);
            return ToResponse(role, await roles.ListAccess([role.Id], ct));
        }

        public async Task<ProductRoleResponse> Create(int productId, ProductRoleRequest request, CancellationToken ct = default)
        {
            await EnsureProduct(productId, ct);
            var key = await CheckKey(productId, request.RoleKey, null, ct);
            var access = request.Access is null ? null : await CheckAccess(productId, request.Access, ct);

            var role = await roles.AddAsync(new ProductRole
            {
                ProductId = productId,
                RoleKey = key,
                Name = request.Name.Trim(),
                Description = request.Description,
                DisplayOrder = request.DisplayOrder
            }, ct);
            if (access is not null) await roles.ReplaceAccess(role.Id, access, ct);
            return await Get(productId, role.Id, ct);
        }

        public async Task<ProductRoleResponse> Update(int productId, int roleId, ProductRoleRequest request, CancellationToken ct = default)
        {
            var role = await FindRole(productId, roleId, ct);
            var key = await CheckKey(productId, request.RoleKey, roleId, ct);
            var access = request.Access is null ? null : await CheckAccess(productId, request.Access, ct);

            role.RoleKey = key;
            role.Name = request.Name.Trim();
            role.Description = request.Description;
            role.DisplayOrder = request.DisplayOrder;
            await roles.UpdateAsync(role, ct);
            if (access is not null) await roles.ReplaceAccess(role.Id, access, ct);
            return await Get(productId, roleId, ct);
        }

        public async Task<ProductRoleResponse> SetAccess(int productId, int roleId, List<RoleAccessItem> access, CancellationToken ct = default)
        {
            var role = await FindRole(productId, roleId, ct);
            await roles.ReplaceAccess(role.Id, await CheckAccess(productId, access, ct), ct);
            return await Get(productId, roleId, ct);
        }

        public async Task Delete(int productId, int roleId, CancellationToken ct = default)
        {
            var role = await FindRole(productId, roleId, ct);
            await roles.DeleteAsync(role, ct);
        }

        #region Helpers

        private async Task EnsureProduct(int productId, CancellationToken ct)
        {
            _ = await products.FindByIdAsync(productId, ct)
                ?? throw new KeyNotFoundException($"Product {productId} not found.");
        }

        private async Task<ProductRole> FindRole(int productId, int roleId, CancellationToken ct) =>
            await roles.Get(productId, roleId, ct)
            ?? throw new KeyNotFoundException($"Product {productId} has no role {roleId}.");

        private async Task<string> CheckKey(int productId, string roleKey, int? exceptRoleId, CancellationToken ct)
        {
            var key = (roleKey ?? string.Empty).Trim();
            if (!RoleKeyPattern().IsMatch(key))
                throw new ValidationException($"Role key '{roleKey}' is invalid: use letters, digits, '_' or '-', starting with a letter.");
            if (await roles.KeyExists(productId, key, exceptRoleId, ct))
                throw new ValidationException($"Product {productId} already has a role with key '{key}'.");
            return key;
        }

        // Every feature must belong to the product, and every page to its feature. Duplicates are merged (edit wins).
        private async Task<List<ProductRoleAccess>> CheckAccess(int productId, List<RoleAccessItem> items, CancellationToken ct)
        {
            var productFeatures = (await features.GetallProductFeatures(productId)).Select(f => f.Id).ToHashSet();
            var pageFeature = (await pages.FindAllAsync(p => productFeatures.Contains(p.ProductFeatureId), ct))
                .ToDictionary(p => p.Id, p => p.ProductFeatureId);

            foreach (var a in items)
            {
                if (!productFeatures.Contains(a.FeatureId))
                    throw new ValidationException($"Feature {a.FeatureId} is not a feature of product {productId}.");
                if (a.PageId.HasValue && (!pageFeature.TryGetValue(a.PageId.Value, out var fid) || fid != a.FeatureId))
                    throw new ValidationException($"Page {a.PageId} is not a page of feature {a.FeatureId}.");
            }

            return items
                .GroupBy(a => (a.FeatureId, a.PageId))
                .Select(g => new ProductRoleAccess { ProductFeatureId = g.Key.FeatureId, FeaturePageId = g.Key.PageId, CanEdit = g.Any(x => x.CanEdit) })
                .ToList();
        }

        private static ProductRoleResponse ToResponse(ProductRole r, IEnumerable<ProductRoleAccess> access) =>
            new(r.Id, r.ProductId, r.RoleKey, r.Name, r.Description, r.DisplayOrder,
                access.Select(a => new RoleAccessItem(a.ProductFeatureId, a.FeaturePageId, a.CanEdit)).ToList());

        #endregion
    }
}
