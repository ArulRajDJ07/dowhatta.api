using DoWhatta.API.Product.Apps.Konnet.Features.FieldPartners;
using DoWhatta.API.Product.Apps.Konnet.Features.FieldPartners.Command;
using System.Security.Claims;
using System.Text.Json;
using DoWhatta.API.Product.Apps.Konnet.Features.FieldPartners.Query;
using DoWhatta.Platform.DTO.Features.FieldPartners.Models;
using MediatR;
using DoWhatta.Platform.Entities;
using Microsoft.AspNetCore.Mvc;

using Microsoft.AspNetCore.Authorization;

[Authorize]
[Route("api/product/[controller]")]
    [ApiController]
    public class FieldPartnerController(IMediator mediator, IFieldPartnerProfileService profiles, DoWhatta.API.Product.Services.FileStore files) : ControllerBase
    {
        /// <summary>Fields of the signed-in partner that hold an uploaded file id.</summary>
        private static readonly string[] FileFields = ["PanCard", "ProfilePhoto", "DrivingLicense"];

        /// <summary>Every partner with bank, PAN, Aadhaar and licence details. Admin only, whatever the read guard knows about the product.</summary>
        [HttpGet("GetAll")]
        public async Task<ActionResult<List<FieldPartnerResponse>>> GetAll()
        {
            if (NotAdmin("Only an Admin can see all field partners.") is { } refused) return refused;
            return await mediator.Send(new FindAllFieldPartnerQuery());
        }

        /// <summary>Adds a partner, approved at once. Admin only; self-registered partners are created by PATCH me and start Pending.</summary>
        [HttpPost]
        public async Task<ActionResult<FieldPartnerResponse>> Create([FromBody] AddFieldPartnerRequest request, CancellationToken ct)
        {
            if (NotAdmin("Only an Admin can add a field partner.") is { } refused) return refused;
            var created = await mediator.Send(new AddFieldPartnerCommand(request));
            return await profiles.SetApprovalStatus(created.Id, ApprovalStatuses.Approved, ct);
        }

        /// <summary>Approves a partner so they can be given tasks. Admin only.</summary>
        [HttpPost("{id:int}/approve")]
        public Task<ActionResult<FieldPartnerResponse>> Approve(int id, CancellationToken ct) => SetStatus(id, ApprovalStatuses.Approved, ct);

        /// <summary>Rejects a partner. Admin only.</summary>
        [HttpPost("{id:int}/reject")]
        public Task<ActionResult<FieldPartnerResponse>> Reject(int id, CancellationToken ct) => SetStatus(id, ApprovalStatuses.Rejected, ct);

        private async Task<ActionResult<FieldPartnerResponse>> SetStatus(int id, string status, CancellationToken ct)
        {
            if (!DoWhatta.API.Product.Apps.Konnet.Features.Home.KonnetCaller.From(User).IsAdmin)
                return Problem("Only an Admin can approve or reject partners.", statusCode: StatusCodes.Status403Forbidden, title: "Forbidden");
            return await profiles.SetApprovalStatus(id, status, ct);
        }

        /// <summary>Body of PUT {id}/type.</summary>
        public sealed class SetPartnerTypeRequest { public string? PartnerType { get; set; } }

        /// <summary>
        /// Makes a partner Standard or Trusted. Admin only. A Trusted partner's new apartments are approved at once; a Standard
        /// partner's wait for an Admin. Only the partner's own later additions are affected: apartments already added keep their status.
        /// </summary>
        [HttpPut("{id:int}/type")]
        public async Task<ActionResult<FieldPartnerResponse>> SetType(int id, [FromBody] SetPartnerTypeRequest request, CancellationToken ct)
        {
            if (NotAdmin("Only an Admin can change a field partner's type.") is { } refused) return refused;
            return await profiles.SetPartnerType(id, request.PartnerType, ct);
        }

        /// <summary>Partners waiting for approval (id, name or mobile number, city). Admin only.</summary>
        [HttpGet("pending")]
        public async Task<ActionResult<List<PendingPartnerItem>>> Pending(CancellationToken ct)
        {
            if (!DoWhatta.API.Product.Apps.Konnet.Features.Home.KonnetCaller.From(User).IsAdmin)
                return Problem("Only an Admin can see partners waiting for approval.", statusCode: StatusCodes.Status403Forbidden, title: "Forbidden");
            return await profiles.ListPending(ct);
        }

        [HttpPut("{id}")]
        public async Task<ActionResult<FieldPartnerResponse>> Update(int id, [FromBody] AddFieldPartnerRequest request)
        {
            if (NotAdmin("Only an Admin can change a field partner by id.") is { } refused) return refused;
            request.Id = id;
            return await mediator.Send(new UpdateFieldPartnerCommand(request));
        }

        /// <summary>Changes only the fields in the body, e.g. {"bankName":"SBI"}.</summary>
        [HttpPatch("{id:int}")]
        public async Task<ActionResult<FieldPartnerProfileResponse>> Patch(int id, [FromBody] JsonElement changes, CancellationToken ct)
        {
            if (NotAdmin("Only an Admin can change a field partner by id.") is { } refused) return refused;
            return await profiles.Patch(id, changes, ct);
        }

        /// <summary>403 unless the caller is an Admin. A partner changes only their own record, through PATCH me.</summary>
        private ObjectResult? NotAdmin(string message) =>
            DoWhatta.API.Product.Apps.Konnet.Features.Home.KonnetCaller.From(User).IsAdmin
                ? null
                : Problem(message, statusCode: StatusCodes.Status403Forbidden, title: "Forbidden");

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

            // Document fields hold the id of a file the caller uploaded (api/product/files), nothing else.
            if (changes.ValueKind == JsonValueKind.Object)
            {
                var errors = new Dictionary<string, string[]>();
                foreach (var prop in changes.EnumerateObject().Where(p => FileFields.Contains(p.Name, StringComparer.OrdinalIgnoreCase)))
                {
                    var id = prop.Value.ValueKind == JsonValueKind.String ? prop.Value.GetString() : null;
                    if (string.IsNullOrWhiteSpace(id)) continue;   // empty is handled by the required-field rules
                    if (!await files.IsUploadedBy(User, id, ct)) errors[prop.Name] = ["Upload the file again"];
                }
                if (errors.Count > 0)
                    return ValidationProblem(new ValidationProblemDetails(errors) { Status = 400, Title = "One or more validation errors occurred." });
            }
            return await profiles.PatchMine(mobile, changes, ct);
        }

        [HttpDelete("{id}")]
        public async Task<ActionResult<long>> Delete(long id)
        {
            if (NotAdmin("Only an Admin can delete a field partner.") is { } refused) return refused;
            return await mediator.Send(new DeleteFieldPartnerCommand(id));
        }
    }