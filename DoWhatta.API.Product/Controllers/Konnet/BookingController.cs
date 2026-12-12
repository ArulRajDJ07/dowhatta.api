using DoWhatta.API.Product.Apps.Konnet.Features.Bookings;
using DoWhatta.API.Product.Apps.Konnet.Features.Home;
using DoWhatta.Platform.DTO.Features.Bookings.Models;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DoWhatta.API.Product.Controllers.Konnet
{
    [Authorize]
    [Route("api/product/[controller]")]
    [ApiController]
    public class BookingController(IMediator mediator, IKonnetHomeService home) : ControllerBase
    {
        /// <summary>
        /// Bookings that concern the signed-in user: for their apartments (contact number) and their brands (phone),
        /// with apartment, brand and event names.
        /// </summary>
        [HttpGet("mine")]
        public async Task<ActionResult<List<HomeBooking>>> GetMine(CancellationToken ct)
        {
            var caller = KonnetCaller.From(User);
            if (caller.Mobile is null) return Problem("Sign in with your mobile number (OTP) first.", statusCode: StatusCodes.Status403Forbidden, title: "Forbidden");
            return await home.MyBookings(caller, ct);
        }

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
