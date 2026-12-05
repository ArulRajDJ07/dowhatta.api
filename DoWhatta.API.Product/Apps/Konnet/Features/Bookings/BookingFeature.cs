using AutoMapper;
using DoWhatta.API.Product.Data.Konnet.Repositories.Interfaces;
using DoWhatta.Platform.Data.Mediator.BaseCommands;
using DoWhatta.Platform.Data.Mediator.Handlers;
using DoWhatta.Platform.Data.Mediator.Queries;
using DoWhatta.Platform.DTO.Features.Bookings.Models;
using DoWhatta.Platform.Entities;

namespace DoWhatta.API.Product.Apps.Konnet.Features.Bookings
{
    public record FindAllBookingQuery : BaseFindAllQuery<BookingResponse>;

    public record AddBookingCommand(AddBookingRequest Request)
        : BaseAddCommand<AddBookingRequest, BookingResponse>(Request);

    public record UpdateBookingCommand(AddBookingRequest Request)
        : BaseUpdateCommand<AddBookingRequest, BookingResponse>(Request);

    public class FindAllBookingHandler(IMapper mapper, IBookingRepository repository)
        : FindAllHandler<FindAllBookingQuery, BookingResponse, Booking, IBookingRepository>(mapper, repository);

    public class AddBookingHandler(IMapper mapper, IBookingRepository repository)
        : BaseAddHandler<AddBookingCommand, AddBookingRequest, Booking, IBookingRepository, BookingResponse>(mapper, repository);

    public class UpdateBookingHandler(IMapper mapper, IBookingRepository repository)
        : BaseUpdateHandler<UpdateBookingCommand, AddBookingRequest, Booking, IBookingRepository, BookingResponse>(mapper, repository);

    public class BookingMapper : Profile
    {
        public BookingMapper()
        {
            // OrganizationId is never taken from the request; the DbContext sets it from the token.
            CreateMap<AddBookingRequest, Booking>().ForMember(d => d.OrganizationId, o => o.Ignore());
            CreateMap<Booking, BookingResponse>();
        }
    }
}
