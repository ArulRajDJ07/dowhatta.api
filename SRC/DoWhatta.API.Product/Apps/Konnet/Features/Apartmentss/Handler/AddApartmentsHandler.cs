using AutoMapper;
using DoWhatta.Platform.Data.Mediator.Handlers;
using DoWhatta.Platform.DTO.Features.Apartmentss.Models;
using DoWhatta.Platform.Entities;
using DoWhatta.API.Product.Apps.Konnet.Features.Apartmentss.Command;
using DoWhatta.API.Product.Data.Konnet.Repositories.Interfaces;

namespace DoWhatta.API.Product.Apps.Konnet.Features.Apartmentss.Handler
    {
        public class AddApartmentsHandler(IMapper mapper, IApartmentsRepository apartmentsRepository)
            : BaseAddHandler<AddApartmentsCommand, AddApartmentsRequest, Apartments, IApartmentsRepository, ApartmentsResponse>(mapper, apartmentsRepository);
        
        public class UpdateApartmentsHandler(IMapper mapper, IApartmentsRepository apartmentsRepository)
            : BaseUpdateHandler<UpdateApartmentsCommand, AddApartmentsRequest, Apartments, IApartmentsRepository, ApartmentsResponse>(mapper, apartmentsRepository);
    }