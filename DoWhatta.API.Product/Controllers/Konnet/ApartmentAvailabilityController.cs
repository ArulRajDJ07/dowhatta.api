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
