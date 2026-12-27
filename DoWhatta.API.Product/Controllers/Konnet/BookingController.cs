using AutoMapper;
using DoWhatta.API.Product.Apps.Konnet.Features.Bookings;
using DoWhatta.API.Product.Apps.Konnet.Features.Home;
using DoWhatta.API.Product.Data.Konnet.Repositories.Interfaces;
using DoWhatta.Platform.DTO.Features.Bookings.Models;
using DoWhatta.Platform.Entities;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace DoWhatta.API.Product.Controllers.Konnet
{
    [Authorize]
    [Route("api/product/[controller]")]
    [ApiController]
    public class BookingController(IMediator mediator, IKonnetHomeService home, IBookingRepository bookings, IApartmentsRepository apartments,
        IBrandRepository brands, IEventRepository events, IMapper mapper, IConfiguration? config = null) : ControllerBase
    {
        public const string Pending = "Pending";
        public const string Cancelled = "Cancelled";
        /// <summary>Booking statuses, as the Booking form lists them.</summary>
        public static readonly string[] Statuses = { Pending, "Confirmed", Cancelled };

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

        /// <summary>
        /// Books a listed apartment for an event. The server decides what must not be trusted from the client: the brand is
        /// the caller's own (Admin may name an existing one), the amount is the apartment's BookingCharges and the status
        /// starts as Pending. Amount and Status in the body are ignored. 409 when the slot is already taken.
        /// </summary>
        [HttpPost]
        public async Task<ActionResult<BookingResponse>> Create([FromBody] AddBookingRequest request, CancellationToken ct)
        {
            var caller = KonnetCaller.From(User);

            var apartment = (await home.ListedApartments(ct)).FirstOrDefault(a => a.Id == request.ApartmentId);
            if (apartment is null) return Invalid(nameof(request.ApartmentId), "Choose an apartment that is listed for booking");

            var ev = (await events.FindAllAsync(e => e.Id == request.EventId && !e.IsDeleted, ct)).FirstOrDefault();
            if (ev is null) return Invalid(nameof(request.EventId), "Choose an existing event");

            var date = request.BookingDate.Date;
            if (date < DateTime.UtcNow.Date) return Invalid(nameof(request.BookingDate), "Choose today or a later date");

            var slot = request.TimeSlot?.Trim();
            if (string.IsNullOrEmpty(slot)) return Invalid(nameof(request.TimeSlot), "Choose a time slot");

            Brand? brand;
            if (caller.IsAdmin)
            {
                brand = (await brands.FindAllAsync(b => b.Id == request.BrandId, ct)).FirstOrDefault();
                if (brand is null) return Invalid(nameof(request.BrandId), "Choose an existing brand");
            }
            else
            {
                if (caller.Mobile is null) return Forbid403("Sign in with your mobile number (OTP) first.");
                brand = (await brands.FindAllAsync(ct)).Where(b => caller.IsMine(b.Phone)).OrderBy(b => b.Id).FirstOrDefault();
                if (brand is null) return Forbid403("There is no brand partner profile for your number, so you cannot book yet.");
                if (DoWhatta.API.Product.Apps.Konnet.Features.Brands.BrandApproval.Blocked(brand)) return Forbid403(DoWhatta.API.Product.Apps.Konnet.Features.Brands.BrandApproval.Message(brand));
            }

            if (await SlotTaken(apartment.Id, date, slot, exceptId: null, ct))
                return SlotTakenProblem();

            request.BrandId = brand.Id;
            request.BookingDate = date;
            request.TimeSlot = slot;
            request.Amount = apartment.BookingCharges;
            request.Status = Pending;
            try { return await mediator.Send(new AddBookingCommand(request), ct); }
            catch (DbUpdateException ex) when (IsSlotClash(ex)) { return SlotTakenProblem(); }
        }

        /// <summary>
        /// Changes the status of a booking (Pending, Confirmed, Cancelled) and nothing else. Only Admin or the apartment's
        /// own partner (contact number) may do it. Re-opening a booking whose slot has since been taken returns 409.
        /// </summary>
        [HttpPut("{id}")]
        public async Task<ActionResult<BookingResponse>> Update(int id, [FromBody] AddBookingRequest request, CancellationToken ct)
        {
            var status = Statuses.FirstOrDefault(s => string.Equals(s, request.Status?.Trim(), StringComparison.OrdinalIgnoreCase));
            if (status is null) return Invalid(nameof(request.Status), $"Status must be one of: {string.Join(", ", Statuses)}");

            var booking = (await bookings.FindAllAsync(b => b.Id == id, ct)).FirstOrDefault();
            if (booking is null) return NotFound();

            var caller = KonnetCaller.From(User);
            if (!caller.IsAdmin)
            {
                var apartment = (await apartments.FindAllAsync(a => a.Id == booking.ApartmentId && !a.IsDeleted, ct)).FirstOrDefault();
                if (apartment is null || !caller.IsMine(apartment.ContactNumber))
                    return Forbid403("Only an admin or the apartment's own partner can change a booking.");
            }

            if (!string.Equals(status, Cancelled, StringComparison.OrdinalIgnoreCase)
                && await SlotTaken(booking.ApartmentId, booking.BookingDate.Date, booking.TimeSlot, exceptId: booking.Id, ct))
                return SlotTakenProblem();

            booking.Status = status;
            try { return mapper.Map<BookingResponse>(await bookings.UpdateAsync(booking, ct)); }
            catch (DbUpdateException ex) when (IsSlotClash(ex)) { return SlotTakenProblem(); }
        }

        /// <summary>
        /// The apartment's own partner (or Admin, for any booking) accepts a Pending request: it becomes Confirmed. Confirming a
        /// Confirmed booking is a no-op; a Cancelled one, or one whose date has passed, is 409. 403 for anyone else, brands included.
        /// </summary>
        [HttpPost("{id:int}/confirm")]
        public Task<ActionResult<BookingResponse>> Confirm(int id, CancellationToken ct) => Respond(id, confirm: true, ct);

        /// <summary>
        /// The apartment's own partner (or Admin) turns a Pending request down: it becomes Cancelled, which frees the slot, with
        /// no cancellation charge. Declining a Cancelled booking is a no-op; a Confirmed one is 409 (it was already accepted).
        /// 403 for anyone else, brands included.
        /// </summary>
        [HttpPost("{id:int}/decline")]
        public Task<ActionResult<BookingResponse>> Decline(int id, CancellationToken ct) => Respond(id, confirm: false, ct);

        private async Task<ActionResult<BookingResponse>> Respond(int id, bool confirm, CancellationToken ct)
        {
            var booking = (await bookings.FindAllAsync(b => b.Id == id, ct)).FirstOrDefault();
            if (booking is null) return NotFound();

            var caller = KonnetCaller.From(User);
            if (!caller.IsAdmin)
            {
                var apartment = (await apartments.FindAllAsync(a => a.Id == booking.ApartmentId && !a.IsDeleted, ct)).FirstOrDefault();
                if (!caller.Is(KonnetCaller.ApartmentPartner) || apartment is null || !caller.IsMine(apartment.ContactNumber))
                    return Forbid403("Only an admin or the apartment's own partner can confirm or decline a booking.");
            }

            if (confirm)
            {
                if (BookingResponseRules.IsConfirmed(booking.Status)) return mapper.Map<BookingResponse>(booking);
                if (BookingResponseRules.IsCancelled(booking.Status)) return Conflict409("This booking was cancelled, so it cannot be confirmed.");
                if (!BookingResponseRules.CanConfirm(booking.Status, booking.BookingDate, BookingClock.Today(config?[BookingClock.Setting])))
                    return Conflict409("This booking's date has passed, so it can no longer be confirmed. Decline it instead.");
                booking.Status = "Confirmed";
            }
            else
            {
                if (BookingResponseRules.IsCancelled(booking.Status)) return mapper.Map<BookingResponse>(booking);
                if (!BookingResponseRules.CanDecline(booking.Status)) return Conflict409("This booking is already confirmed, so it cannot be declined here.");
                booking.Status = Cancelled;
                booking.CancellationCharge = 0m;
            }
            return mapper.Map<BookingResponse>(await bookings.UpdateAsync(booking, ct));
        }

        private ObjectResult Conflict409(string message) =>
            Problem(message, statusCode: StatusCodes.Status409Conflict, title: "Conflict");

        /// <summary>
        /// A brand cancels its own booking, whether it is Pending or already accepted (Confirmed), until its date has passed (409 after); nothing else about the
        /// booking can change here. Admin may cancel any booking. Cancelling a cancelled booking is a no-op. A booking records
        /// no payment today and the API cannot collect or refund money, so a late-cancellation charge (see <see cref="CancellationPolicy"/>) is only recorded on the booking, never collected.
        /// </summary>
        [HttpPost("{id:int}/cancel")]
        public async Task<ActionResult<BookingResponse>> Cancel(int id, CancellationToken ct)
        {
            var booking = (await bookings.FindAllAsync(b => b.Id == id, ct)).FirstOrDefault();
            if (booking is null) return NotFound();

            var caller = KonnetCaller.From(User);
            if (!caller.IsAdmin)
            {
                var brand = (await brands.FindAllAsync(b => b.Id == booking.BrandId, ct)).FirstOrDefault();
                if (brand is null || !caller.IsMine(brand.Phone))
                    return Forbid403("Only the brand that made this booking can cancel it.");
                if (booking.BookingDate.Date < BookingClock.Today(config?[BookingClock.Setting]) && !string.Equals(booking.Status, Cancelled, StringComparison.OrdinalIgnoreCase))
                    return Problem("This booking's date has passed, so it can no longer be cancelled here.", statusCode: StatusCodes.Status409Conflict, title: "Conflict");
            }

            if (!string.Equals(booking.Status, Cancelled, StringComparison.OrdinalIgnoreCase))
            {
                // A brand that cancels late has the charge recorded on the booking; an Admin cancelling for it waives the charge.
                booking.CancellationCharge = caller.IsAdmin ? 0m
                    : CancellationPolicy.Charge(booking.Amount, booking.BookingDate, booking.TimeSlot, CancellationPolicy.From(config), config?[BookingClock.Setting]);
                booking.Status = Cancelled;
                booking = await bookings.UpdateAsync(booking, ct);
            }
            return mapper.Map<BookingResponse>(booking);
        }

        private ObjectResult SlotTakenProblem() =>
            Problem("This apartment is already booked for that date and time slot.", statusCode: StatusCodes.Status409Conflict, title: "Conflict");

        /// <summary>The unique index UX_Booking_LiveSlot caught a clash that the check above missed (two requests at the same instant).</summary>
        private static bool IsSlotClash(DbUpdateException ex) => ex.InnerException?.Message.Contains("UX_Booking_LiveSlot") == true;

        private async Task<bool> SlotTaken(int apartmentId, DateTime date, string slot, int? exceptId, CancellationToken ct) =>
            (await bookings.FindAllAsync(b => b.ApartmentId == apartmentId, ct))
                .Any(b => b.Id != exceptId && b.BookingDate.Date == date
                          && string.Equals(b.TimeSlot.Trim(), slot.Trim(), StringComparison.OrdinalIgnoreCase)
                          && !string.Equals(b.Status, Cancelled, StringComparison.OrdinalIgnoreCase));

        private ActionResult Invalid(string field, string message) =>
            ValidationProblem(new ValidationProblemDetails(new Dictionary<string, string[]> { [field] = [message] })
                { Status = StatusCodes.Status400BadRequest, Title = "One or more validation errors occurred." });

        private ObjectResult Forbid403(string message) =>
            Problem(message, statusCode: StatusCodes.Status403Forbidden, title: "Forbidden");
    }
}
