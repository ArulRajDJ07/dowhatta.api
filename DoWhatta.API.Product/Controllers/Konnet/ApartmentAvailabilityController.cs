using DoWhatta.API.Product.Apps.Konnet.Features.ApartmentAvailabilities;
using DoWhatta.API.Product.Apps.Konnet.Features.Home;
using DoWhatta.API.Product.Data.Konnet.Repositories.Interfaces;
using DoWhatta.Platform.DTO.Features.ApartmentAvailabilities.Models;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DoWhatta.API.Product.Controllers.Konnet
{
    [Authorize]
    [Route("api/product/[controller]")]
    [ApiController]
    public class ApartmentAvailabilityController(IMediator mediator, IApartmentAvailabilityRepository availabilities, IKonnetHomeService home) : ControllerBase
    {
        /// <summary>Every availability row of the organization. Admin only, whatever the read guard knows about the product.</summary>
        [HttpGet("GetAll")]
        public async Task<ActionResult<List<ApartmentAvailabilityResponse>>> GetAll()
        {
            if (!KonnetCaller.From(User).IsAdmin)
                return Problem("Only an Admin can see all availability.", statusCode: StatusCodes.Status403Forbidden, title: "Forbidden");
            return await mediator.Send(new FindAllApartmentAvailabilityQuery());
        }

        /// <summary>
        /// The apartment's current listing (its newest availability row), for the Enable Listings form to show what is saved.
        /// An apartment with no row yet answers an empty listing (everything off). Admin, or the apartment's owner; 404 when
        /// the apartment is not the caller's, so it does not tell whether it exists.
        /// </summary>
        [HttpGet("for/{apartmentId:int}")]
        public async Task<ActionResult<ApartmentAvailabilityResponse>> ForApartment(int apartmentId, CancellationToken ct)
        {
            var caller = KonnetCaller.From(User);
            if (!caller.IsAdmin && !(await home.MyApartments(caller, ct)).Any(a => a.Id == apartmentId))
                return NotFound();
            var row = (await availabilities.FindAllAsync(a => a.ApartmentId == apartmentId, ct)).OrderByDescending(a => a.Id).FirstOrDefault();
            if (row is null) return new ApartmentAvailabilityResponse { ApartmentId = apartmentId };
            return new ApartmentAvailabilityResponse
            {
                Id = row.Id, OrganizationId = row.OrganizationId, ApartmentId = row.ApartmentId, IsListingEnabled = row.IsListingEnabled,
                EnableEntireWeek = row.EnableEntireWeek, AvailableDays = row.AvailableDays, StartTime = row.StartTime, EndTime = row.EndTime,
                EnableForMonth = row.EnableForMonth, ValidFrom = row.ValidFrom, ValidTo = row.ValidTo, IsSuspended = row.IsSuspended,
            };
        }

        /// <summary>Sets an apartment's availability. Admin, or the apartment's owner (the "my apartments" rule, as for PUT).</summary>
        [HttpPost]
        public async Task<ActionResult<ApartmentAvailabilityResponse>> Create([FromBody] AddApartmentAvailabilityRequest request, CancellationToken ct)
        {
            var caller = KonnetCaller.From(User);
            if (!caller.IsAdmin && !(await home.MyApartments(caller, ct)).Any(a => a.Id == request.ApartmentId))
                return Problem("Only the apartment's owner can set its availability.", statusCode: StatusCodes.Status403Forbidden, title: "Forbidden");
            return await mediator.Send(new AddApartmentAvailabilityCommand(request), ct);
        }

        [HttpPut("{id}")]
        public async Task<ActionResult<ApartmentAvailabilityResponse>> Update(int id, [FromBody] AddApartmentAvailabilityRequest request, CancellationToken ct)
        {
            var current = (await availabilities.FindAllAsync(a => a.Id == id, ct)).FirstOrDefault();
            if (current is null) return NotFound();
            var caller = KonnetCaller.From(User);
            if (!caller.IsAdmin)
            {
                // Only the owner of the apartment, and never to move the row to another apartment or lift a suspension.
                if (!(await home.MyApartments(caller, ct)).Any(a => a.Id == current.ApartmentId))
                    return Problem("Only the apartment's owner can change its availability.", statusCode: StatusCodes.Status403Forbidden, title: "Forbidden");
                request.ApartmentId = current.ApartmentId;
                request.IsSuspended = current.IsSuspended;
            }
            request.Id = id;
            return await mediator.Send(new UpdateApartmentAvailabilityCommand(request), ct);
        }
    }
}
