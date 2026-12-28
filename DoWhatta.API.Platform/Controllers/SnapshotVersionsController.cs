using DoWhatta.API.Studio.Versions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DoWhatta.API.Controllers
{
    /// <summary>
    /// Published versions of a product and the organizations pinned to them.
    /// Rollback for everyone: activate an older version. Upgrade or roll back one customer: pin it to a version.
    /// </summary>
    [Route("api/studio/products/{productId:int}")]
    [ApiController]
    [Authorize(Policy = DoWhatta.API.Security.StudioBuilderPolicy.Name)]
    public class SnapshotVersionsController(ISnapshotVersionService service) : ControllerBase
    {
        /// <summary>All published versions, newest first, with the organizations pinned to each.</summary>
        [HttpGet("versions")]
        public Task<List<SnapshotVersionResponse>> ListVersions(int productId) => service.ListVersions(productId);

        /// <summary>Makes a version the active one, served to every organization without a pin.</summary>
        [HttpPost("versions/{version:int}/activate")]
        public Task<SnapshotVersionResponse> Activate(int productId, int version) => service.Activate(productId, version);

        /// <summary>Recomputes a version's content hash and compares it with its manifest.</summary>
        [HttpGet("versions/{version:int}/verify")]
        public Task<SnapshotVerifyResponse> Verify(int productId, int version) => service.Verify(productId, version);

        [HttpGet("pins")]
        public Task<List<OrganizationPinResponse>> ListPins(int productId) => service.ListPins(productId);

        /// <summary>Pins an organization to a published version (creates or moves the pin).</summary>
        [HttpPut("pins/{organizationId:int}")]
        public Task<OrganizationPinResponse> Pin(int productId, int organizationId, [FromBody] PinRequest request) =>
            service.Pin(productId, organizationId, request.Version);

        /// <summary>Removes the pin; the organization follows the active version again.</summary>
        [HttpDelete("pins/{organizationId:int}")]
        public async Task<IActionResult> Unpin(int productId, int organizationId)
        {
            await service.Unpin(productId, organizationId);
            return NoContent();
        }
    }
}
