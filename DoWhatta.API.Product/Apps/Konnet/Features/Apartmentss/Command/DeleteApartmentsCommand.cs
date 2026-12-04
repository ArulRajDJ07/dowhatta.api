using DoWhatta.Platform.Data.Mediator.BaseCommands;
using DoWhatta.Platform.DTO.Features.Apartmentss.Models;

namespace DoWhatta.API.Product.Apps.Konnet.Features.Apartmentss.Command
    {
        public record DeleteApartmentsCommand(long Id) : BaseDeleteCommand<long>(Id);
    }