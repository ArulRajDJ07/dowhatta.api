    using AutoMapper;
    using DoWhatta.Platform.Data.Mediator.Handlers;
    using DoWhatta.Platform.DTO.Features.Apartmentss.Models;
    using DoWhatta.Platform.Entities;
    using DoWhatta.API.Repositories.Interface;
    using DoWhatta.API.Features.Apartmentss.Command;

    namespace DoWhatta.API.Features.Apartmentss.Handler
    {
        public class AddApartmentsHandler(IMapper mapper, IApartmentsRepository apartmentsRepository)
            : BaseAddHandler<AddApartmentsCommand, AddApartmentsRequest, Apartments, IApartmentsRepository, ApartmentsResponse>(mapper, apartmentsRepository);
    }