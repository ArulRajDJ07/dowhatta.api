    using DoWhatta.Platform.Data.Mediator.BaseCommands;
    using DoWhatta.Platform.DTO.Features.Apartmentss.Models;

    namespace DoWhatta.API.Features.Apartmentss.Command
    {
        public record AddApartmentsCommand(AddApartmentsRequest apartmentsRequest)
            : BaseAddCommand<AddApartmentsRequest, ApartmentsResponse>(apartmentsRequest);
    }