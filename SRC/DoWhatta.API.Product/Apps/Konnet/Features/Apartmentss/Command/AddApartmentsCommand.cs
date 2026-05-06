using DoWhatta.Platform.Data.Mediator.BaseCommands;
using DoWhatta.Platform.DTO.Features.Apartmentss.Models;

namespace DoWhatta.API.Product.Apps.Konnet.Features.Apartmentss.Command
    {
        public record AddApartmentsCommand(AddApartmentsRequest apartmentsRequest)
            : BaseAddCommand<AddApartmentsRequest, ApartmentsResponse>(apartmentsRequest);
        
        public record UpdateApartmentsCommand(AddApartmentsRequest apartmentsRequest)
            : BaseUpdateCommand<AddApartmentsRequest, ApartmentsResponse>(apartmentsRequest);
    }