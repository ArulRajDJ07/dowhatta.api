using DoWhatta.API.Product.Apps.Konnet.Features.FieldPartners;
using DoWhatta.API.Product.Apps.Konnet.Features.FieldPartners.Command;
using System.Security.Claims;
using System.Text.Json;
using DoWhatta.API.Product.Apps.Konnet.Features.FieldPartners.Query;
using DoWhatta.Platform.DTO.Features.FieldPartners.Models;
using MediatR;
using Microsoft.AspNetCore.Mvc;

using Microsoft.AspNetCore.Authorization;

[Authorize]
[Route("api/product/[controller]")]
    [ApiController]
    public class FieldPartnerController(IMediator mediator, IFieldPartnerProfileService profiles) : ControllerBase
    {
        [HttpGet("GetAll")]
        public async Task<List<FieldPartnerResponse>> GetAll() =>
            await mediator.Send(new FindAllFieldPartnerQuery());

        [HttpPost]
        public async Task<FieldPartnerResponse> Create([FromBody] AddFieldPartnerRequest request) =>
            await mediator.Send(new AddFieldPartnerCommand(request));

        [HttpPut("{id}")]
        public async Task<FieldPartnerResponse> Update(int id, [FromBody] AddFieldPartnerRequest request)
        {
            request.Id = id;
            return await mediator.Send(new UpdateFieldPartnerCommand(request));
        }

        /// <summary>Changes only the fields in the body, e.g. {"bankName":"SBI"}.</summary>
        [HttpPatch("{id:int}")]
        public Task<FieldPartnerProfileResponse> Patch(int id, [FromBody] JsonElement changes, CancellationToken ct) =>
            profiles.Patch(id, changes, ct);

        /// <summary>The signed-in partner's own record (by the mobile number in the token), with the fields still missing.</summary>
        [HttpGet("me")]
        public async Task<ActionResult<FieldPartnerProfileResponse>> GetMine(CancellationToken ct)
        {
            var mobile = User.FindFirstValue(ClaimTypes.MobilePhone);
            if (string.IsNullOrWhiteSpace(mobile)) return Problem("Sign in with your mobile number (OTP) first.", statusCode: StatusCodes.Status403Forbidden, title: "Forbidden");
            var mine = await profiles.GetMine(mobile, ct);
            return mine is null ? NotFound() : mine;
        }

        /// <summary>Saves part of the signed-in partner's own record: creates it on the first save, then changes only the fields sent.</summary>
        [HttpPatch("me")]
        public async Task<ActionResult<FieldPartnerProfileResponse>> PatchMine([FromBody] JsonElement changes, CancellationToken ct)
        {
            var mobile = User.FindFirstValue(ClaimTypes.MobilePhone);
            if (string.IsNullOrWhiteSpace(mobile)) return Problem("Sign in with your mobile number (OTP) first.", statusCode: StatusCodes.Status403Forbidden, title: "Forbidden");
            return await profiles.PatchMine(mobile, changes, ct);
        }

        [HttpDelete("{id}")]
        public async Task<long> Delete(long id) =>
            await mediator.Send(new DeleteFieldPartnerCommand(id));
    }