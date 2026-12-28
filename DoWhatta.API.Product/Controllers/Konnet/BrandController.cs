using DoWhatta.API.Product.Apps.Konnet.Features.Brands;
using DoWhatta.Platform.DTO.Features.Brands.Models;
using DoWhatta.API.Product.Apps.Konnet.Features.Home;
using DoWhatta.API.Product.Data.Konnet.Repositories.Interfaces;
using DoWhatta.Platform.Entities;
using AutoMapper;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DoWhatta.API.Product.Controllers.Konnet
{
    [Authorize]
    [Route("api/product/[controller]")]
    [ApiController]
    public class BrandController(IMediator mediator, IBrandRepository brands, IMapper mapper) : ControllerBase
    {
        [HttpGet("GetAll")]
        public async Task<List<BrandResponse>> GetAll() =>
            await mediator.Send(new FindAllBrandQuery());

        /// <summary>One row of the Admin's Approve Brands list.</summary>
        public sealed record PendingBrandItem(int Id, string BrandName, string Industry, string ContactName, string Phone, string Status);

        /// <summary>
        /// Adds a brand. A brand an Admin adds is approved at once; a brand that signs up itself starts Pending, whatever
        /// Status it sends.
        /// </summary>
        [HttpPost]
        public async Task<BrandResponse> Create([FromBody] AddBrandRequest request)
        {
            request.Status = KonnetCaller.From(User).IsAdmin ? ApprovalStatuses.Approved : ApprovalStatuses.Pending;
            return await mediator.Send(new AddBrandCommand(request));
        }

        /// <summary>Changes a brand's details. The approval status never changes here; only approve and reject do that.</summary>
        [HttpPut("{id}")]
        public async Task<ActionResult<BrandResponse>> Update(int id, [FromBody] AddBrandRequest request, CancellationToken ct)
        {
            var current = (await brands.FindAllAsync(b => b.Id == id, ct)).FirstOrDefault();
            if (current is null) return NotFound();
            var caller = KonnetCaller.From(User);
            if (!caller.IsAdmin)
            {
                // Only the brand itself (found by its phone number) may change it, and not the fields that decide who owns it.
                if (!caller.IsMine(current.Phone))
                    return Problem("Only the brand itself can change its details.", statusCode: StatusCodes.Status403Forbidden, title: "Forbidden");
                request.Phone = current.Phone;
            }
            request.Id = id;
            request.Status = current.Status;
            return await mediator.Send(new UpdateBrandCommand(request), ct);
        }

        /// <summary>Brands waiting for approval, oldest first. Admin only.</summary>
        [HttpGet("pending")]
        public async Task<ActionResult<List<PendingBrandItem>>> Pending(CancellationToken ct)
        {
            if (!KonnetCaller.From(User).IsAdmin)
                return Problem("Only an Admin can see brands waiting for approval.", statusCode: StatusCodes.Status403Forbidden, title: "Forbidden");
            return (await brands.FindAllAsync(b => b.Status == ApprovalStatuses.Pending, ct))
                .OrderBy(b => b.Id)
                .Select(b => new PendingBrandItem(b.Id, b.BrandName, b.Industry, b.ContactName, b.Phone, b.Status!))
                .ToList();
        }

        /// <summary>Approves a brand so it can book and promote. Admin only.</summary>
        [HttpPost("{id:int}/approve")]
        public Task<ActionResult<BrandResponse>> Approve(int id, CancellationToken ct) => SetStatus(id, ApprovalStatuses.Approved, ct);

        /// <summary>Rejects a brand. Admin only.</summary>
        [HttpPost("{id:int}/reject")]
        public Task<ActionResult<BrandResponse>> Reject(int id, CancellationToken ct) => SetStatus(id, ApprovalStatuses.Rejected, ct);

        private async Task<ActionResult<BrandResponse>> SetStatus(int id, string status, CancellationToken ct)
        {
            if (!KonnetCaller.From(User).IsAdmin)
                return Problem("Only an Admin can approve or reject brands.", statusCode: StatusCodes.Status403Forbidden, title: "Forbidden");
            var brand = (await brands.FindAllAsync(b => b.Id == id, ct)).FirstOrDefault();
            if (brand is null) return NotFound();
            brand.Status = status;
            return mapper.Map<BrandResponse>(await brands.UpdateAsync(brand, ct));
        }
    }
}
