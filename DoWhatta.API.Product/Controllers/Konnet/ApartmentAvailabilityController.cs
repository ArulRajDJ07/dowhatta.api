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
        [HttpGet("GetAll")]
        public async Task<List<ApartmentAvailabilityResponse>> GetAll() =>
            await mediator.Send(new FindAllApartmentAvailabilityQuery());

        [HttpPost]
        public async Task<ApartmentAvailabilityResponse> Create([FromBody] AddApartmentAvailabilityRequest request) =>
            await mediator.Send(new AddApartmentAvailabilityCommand(request));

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
