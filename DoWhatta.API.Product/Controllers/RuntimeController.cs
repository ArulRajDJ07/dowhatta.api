using DoWhatta.API.Product.Runtime.Query;
using DoWhatta.Platform.Core.Runtime.Abstractions;
using DoWhatta.Platform.DTO.Runtime.Models;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DoWhatta.API.Runtime
{
    [Route("api/product/runtime")]
    [ApiController]
    [Authorize]
    public sealed class RuntimeController : ControllerBase
    {
        #region Fields

        private readonly IMediator _mediator;
        private readonly IApplicationContextSnapshotStore _snapshots;

        #endregion

        #region Ctor

        public RuntimeController(IMediator mediator, IApplicationContextSnapshotStore snapshots)
        {
            _mediator = mediator;
            _snapshots = snapshots;
        }

        #endregion

        #region Endpoints

        /// <param name="platform">Optional: "Portal" or "Mobile" returns only that platform's menus.</param>
        [HttpGet("context")]
        public Task<ApplicationRuntimeContextDto> GetRuntimeContext([FromQuery] long? organizationId, [FromQuery] long? productId, [FromQuery] string? platform) =>
            _mediator.Send(new BuildApplicationRuntimeContextQuery(organizationId, productId, platform));

        [HttpGet("snapshot/active")]
        public async Task<ActionResult<ApplicationContextSnapshotDto>> GetActiveSnapshot([FromQuery] long organizationId, [FromQuery] long productId, CancellationToken ct)
        {
            var snapshot = await _snapshots.GetActiveSnapshot(organizationId, productId, ct);
            if (snapshot is null) return NotFound();
            return Ok(snapshot);
        }

        [HttpGet("snapshot/{snapshotId}")]
        public async Task<ActionResult<ApplicationContextSnapshotDto>> GetSnapshotById([FromRoute] string snapshotId, CancellationToken ct)
        {
            var snapshot = await _snapshots.GetSnapshotById(snapshotId, ct);
            if (snapshot is null) return NotFound();
            return Ok(snapshot);
        }

        #endregion
    }
}
