using DoWhatta.API.Product.Apps.Konnet.Features.Bookings;
using DoWhatta.Platform.DTO.Features.Bookings.Models;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DoWhatta.API.Product.Controllers.Konnet
{
    [Authorize]
    [Route("api/product/[controller]")]
    [ApiController]
    public class BookingController(IMediator mediator) : ControllerBase
    {
        [HttpGet("GetAll")]
        public async Task<List<BookingResponse>> GetAll() =>
            await mediator.Send(new FindAllBookingQuery());

        [HttpPost]
        public async Task<BookingResponse> Create([FromBody] AddBookingRequest request) =>
            await mediator.Send(new AddBookingCommand(request));

        [HttpPut("{id}")]
        public async Task<BookingResponse> Update(int id, [FromBody] AddBookingRequest request)
        {
            request.Id = id;
            return await mediator.Send(new UpdateBookingCommand(request));
        }
    }
}
