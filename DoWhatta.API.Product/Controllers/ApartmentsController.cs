using AutoMapper;
using DoWhatta.API.Product.Apps.Konnet.Features.Apartmentss;
using DoWhatta.API.Product.Apps.Konnet.Features.Apartmentss.Command;
using DoWhatta.API.Product.Apps.Konnet.Features.Home;
using DoWhatta.API.Product.Data.Konnet.Repositories.Interfaces;
using DoWhatta.API.Product.Apps.Konnet.Features.Apartmentss.Query;
using DoWhatta.Platform.DTO.Features.Apartmentss.Models;
using DoWhatta.Platform.Entities;
using MediatR;
using Microsoft.AspNetCore.Mvc;

using Microsoft.AspNetCore.Authorization;

[Authorize]
[Route("api/product/[controller]")]
    [ApiController]
    public class ApartmentsController(IMediator mediator, IKonnetHomeService home, IApartmentsRepository apartments, IMapper mapper, ApartmentPhotos photos, IApartmentChangeLog? changeLog = null) : ControllerBase
    {
        [HttpGet("GetAll")]
        public async Task<List<ApartmentsResponse>> GetAll() =>
            await mediator.Send(new FindAllApartmentsQuery());

        /// <summary>
        /// Apartments that are the signed-in user's: those they added as a field partner, and those with their
        /// mobile number as contact number (an apartment partner's own).
        /// </summary>
        [HttpGet("mine")]
        public async Task<ActionResult<List<ApartmentsResponse>>> GetMine(CancellationToken ct)
        {
            var caller = KonnetCaller.From(User);
            if (caller.Mobile is null) return Problem("Sign in with your mobile number (OTP) first.", statusCode: StatusCodes.Status403Forbidden, title: "Forbidden");
            return mapper.Map<List<ApartmentsResponse>>(await home.MyApartments(caller, ct));
        }

        /// <summary>
        /// What the Add Apartment form starts with, so nobody fills in every step and is stopped at Save. Someone who is not an
        /// Admin and has no field partner profile can only save an apartment with their own number as contact number, so the
        /// number is filled in (they can still change it). A Field Partner in that state is also told the profile is missing
        /// (ProfileNotice), so the form can say so before it starts and link to the profile step.
        /// </summary>
        [HttpGet("new")]
        public async Task<ActionResult<ApartmentDraft>> GetNew(CancellationToken ct)
        {
            var caller = KonnetCaller.From(User);
            if (caller.IsAdmin || caller.Mobile is null) return new ApartmentDraft(null, null);
            var partner = await home.FindFieldPartner(caller, ct);
            return ApartmentDraft.For(caller, partner is not null);
        }

        /// <summary>Apartments listed for booking (listing switched on, not suspended), for brand partners to choose from.</summary>
        [HttpGet("listed")]
        public async Task<List<ApartmentsResponse>> GetListed(CancellationToken ct) =>
            mapper.Map<List<ApartmentsResponse>>(await home.ListedApartments(ct));

        /// <summary>
        /// One apartment, for the View and edit screen: the owner's (added by them as a field partner, or with their number
        /// as contact number) or any, for Admin. Ticked lists come back as the comma-separated text they are saved as.
        /// </summary>
        [HttpGet("{id:int}")]
        public async Task<ActionResult<ApartmentsResponse>> GetById(int id, CancellationToken ct)
        {
            var current = (await apartments.FindAllAsync(a => a.Id == id, ct)).FirstOrDefault();
            if (current is null) return NotFound();
            var caller = KonnetCaller.From(User);
            if (!caller.IsAdmin && !await IsMine(caller, id, ct))
                return Problem("Only the apartment's owner can open it.", statusCode: StatusCodes.Status403Forbidden, title: "Forbidden");
            return mapper.Map<ApartmentsResponse>(current);
        }

        /// <summary>Adds an apartment. When a field partner adds it, it is recorded as theirs (FieldPartnerID), so it shows on their home.</summary>
        [HttpPost]
        public async Task<ActionResult<ApartmentsResponse>> Create([FromBody] AddApartmentsRequest request, CancellationToken ct)
        {
            var caller = KonnetCaller.From(User);
            var partner = await home.FindFieldPartner(caller, ct);

            // Nothing may be saved that its creator could not see afterwards: "mine" finds an apartment by the adding
            // field partner (FieldPartnerID) or by the signed-in number as contact number. Admin sees all apartments.
            if (!caller.IsAdmin && partner is null)
            {
                if (caller.Mobile is null)
                    return Problem("Sign in with your mobile number (OTP) first.", statusCode: StatusCodes.Status403Forbidden, title: "Forbidden");
                if (string.IsNullOrWhiteSpace(request.ContactNumber))
                    request.ContactNumber = caller.Mobile;   // an apartment partner's own apartment
                else if (!caller.IsMine(request.ContactNumber))
                    return Problem("There is no field partner profile for your number, so this apartment would not show in My Apartments. Finish your profile, or use your own number as the contact number.",
                        statusCode: StatusCodes.Status409Conflict, title: "Conflict");
            }

            if (await photos.Validate(User, request.Photos, null, ct) is { } photoError)
                return ValidationProblem(new ValidationProblemDetails(new Dictionary<string, string[]> { ["Photos"] = [photoError] }) { Status = 400 });

            var created = await mediator.Send(new AddApartmentsCommand(request));
            if (created is null) return created!;

            // A Standard field partner's apartment waits for an Admin before it can be listed. A Trusted (and approved) partner's,
            // an Admin's and an apartment partner's is approved at once. The status comes from the server, never from the request.
            var entity = await apartments.FindByIdAsync(created.Id, ct);
            if (entity is not null)
            {
                var changed = false;
                if (partner is not null && entity.FieldPartnerID != partner.Id) { entity.FieldPartnerID = partner.Id; changed = true; }
                var status = partner is not null && NeedsApproval(caller, partner) ? ApprovalStatuses.Pending : ApprovalStatuses.Approved;
                if (entity.ApprovalStatus != status) { entity.ApprovalStatus = status; changed = true; }
                if (changed) created = mapper.Map<ApartmentsResponse>(await apartments.UpdateAsync(entity, ct));
                if (changeLog is not null)
                    await changeLog.RecordAdded(caller, partner?.FullName, entity, ct);
            }
            return created;
        }

        /// <summary>True when an apartment added by this caller must wait for Admin approval: a field partner who is not an Admin and not Trusted and Approved.</summary>
        public static bool NeedsApproval(KonnetCaller caller, FieldPartner partner) =>
            !caller.IsAdmin
            && !(string.Equals(partner.PartnerType, PartnerTypes.Trusted, StringComparison.OrdinalIgnoreCase)
                 && string.Equals(partner.ApprovalStatus, ApprovalStatuses.Approved, StringComparison.OrdinalIgnoreCase));

        /// <summary>Apartments waiting for approval, oldest first. Admin only.</summary>
        [HttpGet("pending")]
        public async Task<ActionResult<List<ApartmentsResponse>>> Pending(CancellationToken ct)
        {
            if (!KonnetCaller.From(User).IsAdmin)
                return Problem("Only an Admin can see apartments waiting for approval.", statusCode: StatusCodes.Status403Forbidden, title: "Forbidden");
            return mapper.Map<List<ApartmentsResponse>>(
                (await apartments.FindAllAsync(a => !a.IsDeleted && a.ApprovalStatus == ApprovalStatuses.Pending, ct)).OrderBy(a => a.Id).ToList());
        }

        /// <summary>Approves an apartment so it can be listed. Admin only.</summary>
        [HttpPost("{id:int}/approve")]
        public Task<ActionResult<ApartmentsResponse>> Approve(int id, CancellationToken ct) => SetStatus(id, ApprovalStatuses.Approved, ct);

        /// <summary>Rejects an apartment; it cannot be listed. Admin only.</summary>
        [HttpPost("{id:int}/reject")]
        public Task<ActionResult<ApartmentsResponse>> Reject(int id, CancellationToken ct) => SetStatus(id, ApprovalStatuses.Rejected, ct);

        private async Task<ActionResult<ApartmentsResponse>> SetStatus(int id, string status, CancellationToken ct)
        {
            if (!KonnetCaller.From(User).IsAdmin)
                return Problem("Only an Admin can approve or reject apartments.", statusCode: StatusCodes.Status403Forbidden, title: "Forbidden");
            var entity = (await apartments.FindAllAsync(a => a.Id == id && !a.IsDeleted, ct)).FirstOrDefault();
            if (entity is null) return NotFound();
            entity.ApprovalStatus = status;
            return mapper.Map<ApartmentsResponse>(await apartments.UpdateAsync(entity, ct));
        }

        [HttpPut("{id}")]
        public async Task<ActionResult<ApartmentsResponse>> Update(int id, [FromBody] AddApartmentsRequest request, CancellationToken ct)
        {
            var current = (await apartments.FindAllAsync(a => a.Id == id, ct)).FirstOrDefault();
            if (current is null) return NotFound();
            var caller = KonnetCaller.From(User);
            if (!caller.IsAdmin)
            {
                if (!await IsMine(caller, id, ct))
                    return Problem("Only the apartment's owner can change it.", statusCode: StatusCodes.Status403Forbidden, title: "Forbidden");
                // The field that decides whose apartment it is stays as it is (the request has no FieldPartnerID).
                request.ContactNumber = current.ContactNumber;
            }
            // The edit screen shows the contact number read-only and does not send it: keep what is stored.
            if (string.IsNullOrWhiteSpace(request.ContactNumber)) request.ContactNumber = current.ContactNumber;
            if (await photos.Validate(User, request.Photos, current.Photos, ct) is { } photoError)
                return ValidationProblem(new ValidationProblemDetails(new Dictionary<string, string[]> { ["Photos"] = [photoError] }) { Status = 400 });
            request.Id = id;
            // Keep the values from before the save, so Admin can see what the partner changed.
            var before = changeLog?.Snapshot(current);
            var updated = await mediator.Send(new UpdateApartmentsCommand(request));
            if (changeLog is not null && before is not null && (await apartments.FindAllAsync(a => a.Id == id, ct)).FirstOrDefault() is { } after)
                await changeLog.RecordUpdated(caller, (await home.FindFieldPartner(caller, ct))?.FullName, before, after, ct);
            return updated;
        }

        [HttpDelete("{id}")]
        public async Task<ActionResult<long>> Delete(long id, CancellationToken ct)
        {
            if (!(await apartments.FindAllAsync(a => a.Id == id, ct)).Any()) return NotFound();
            var caller = KonnetCaller.From(User);
            if (!caller.IsAdmin && !await IsMine(caller, id, ct))
                return Problem("Only the apartment's owner can delete it.", statusCode: StatusCodes.Status403Forbidden, title: "Forbidden");
            var gone = (await apartments.FindAllAsync(a => a.Id == id, ct)).First();
            var before = changeLog?.Snapshot(gone);
            var result = await mediator.Send(new DeleteApartmentsCommand(id), ct);
            if (changeLog is not null && before is not null)
                await changeLog.RecordDeleted(caller, (await home.FindFieldPartner(caller, ct))?.FullName, before, gone, ct);
            return result;
        }

        /// <summary>Whether the apartment is the caller's: added by them as a field partner, or with their number as contact number.</summary>
        private async Task<bool> IsMine(KonnetCaller caller, long id, CancellationToken ct) =>
            (await home.MyApartments(caller, ct)).Any(a => a.Id == id);
    }