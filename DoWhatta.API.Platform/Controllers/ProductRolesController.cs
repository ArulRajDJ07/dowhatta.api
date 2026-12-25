using DoWhatta.API.Studio.Roles;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DoWhatta.API.Controllers
{
    /// <summary>
    /// A product's roles and the features and pages each may open. Published with the product, so changes reach the
    /// runtime with the next publish. A page no role is attached to stays open to every signed-in user.
    /// </summary>
    [Route("api/studio/products/{productId:int}/roles")]
    [ApiController]
    [Authorize(Policy = DoWhatta.API.Security.StudioBuilderPolicy.Name)]
    public class ProductRolesController(IProductRoleService service) : ControllerBase
    {
        [HttpGet]
        public Task<List<ProductRoleResponse>> List(int productId, CancellationToken ct) => service.List(productId, ct);

        [HttpGet("{roleId:int}")]
        public Task<ProductRoleResponse> Get(int productId, int roleId, CancellationToken ct) => service.Get(productId, roleId, ct);

        [HttpPost]
        public Task<ProductRoleResponse> Create(int productId, [FromBody] ProductRoleRequest request, CancellationToken ct) =>
            service.Create(productId, request, ct);

        [HttpPut("{roleId:int}")]
        public Task<ProductRoleResponse> Update(int productId, int roleId, [FromBody] ProductRoleRequest request, CancellationToken ct) =>
            service.Update(productId, roleId, request, ct);

        /// <summary>Replaces the role's access list. PageId null gives the whole feature.</summary>
        [HttpPut("{roleId:int}/access")]
        public Task<ProductRoleResponse> SetAccess(int productId, int roleId, [FromBody] List<RoleAccessItem> access, CancellationToken ct) =>
            service.SetAccess(productId, roleId, access, ct);

        /// <summary>Soft-deletes the role; its key can be reused.</summary>
        [HttpDelete("{roleId:int}")]
        public async Task<IActionResult> Delete(int productId, int roleId, CancellationToken ct)
        {
            await service.Delete(productId, roleId, ct);
            return NoContent();
        }
    }
}
