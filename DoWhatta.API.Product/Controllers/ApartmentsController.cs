using AutoMapper;
using DoWhatta.API.Product.Apps.Konnet.Features.Apartmentss;
using DoWhatta.API.Product.Apps.Konnet.Features.Apartmentss.Command;
using DoWhatta.API.Product.Apps.Konnet.Features.Home;
using DoWhatta.API.Product.Data.Konnet.Repositories.Interfaces;
using DoWhatta.API.Product.Apps.Konnet.Features.Apartmentss.Query;
using DoWhatta.Platform.DTO.Features.Apartmentss.Models;
using MediatR;
using Microsoft.AspNetCore.Mvc;

using Microsoft.AspNetCore.Authorization;

[Authorize]
[Route("api/product/[controller]")]
    [ApiController]
    public class ApartmentsController(IMediator mediator, IKonnetHomeService home, IApartmentsRepository apartments, IMapper mapper, ApartmentPhotos photos) : ControllerBase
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

        /// <summary>Apartments listed for booking (listing switched on, not suspended), for brand partners to choose from.</summary>
        [HttpGet("listed")]
        public async Task<List<ApartmentsResponse>> GetListed(CancellationToken ct) =>
            mapper.Map<List<ApartmentsResponse>>(await home.ListedApartments(ct));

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
            if (partner is null || created is null) return created!;

            var entity = await apartments.FindByIdAsync(created.Id, ct);
            if (entity is null || entity.FieldPartnerID == partner.Id) return created;
            entity.FieldPartnerID = partner.Id;
            return mapper.Map<ApartmentsResponse>(await apartments.UpdateAsync(entity, ct));
        }

        [HttpPut("{id}")]
        public async Task<ActionResult<ApartmentsResponse>> Update(int id, [FromBody] AddApartmentsRequest request, CancellationToken ct)
        {
            var current = await apartments.FindByIdAsync(id, ct);
            if (await photos.Validate(User, request.Photos, current?.Photos, ct) is { } photoError)
                return ValidationProblem(new ValidationProblemDetails(new Dictionary<string, string[]> { ["Photos"] = [photoError] }) { Status = 400 });
            request.Id = id;
            return await mediator.Send(new UpdateApartmentsCommand(request));
        }

        [HttpDelete("{id}")]
        public async Task<long> Delete(long id) =>
            await mediator.Send(new DeleteApartmentsCommand(id));
    }