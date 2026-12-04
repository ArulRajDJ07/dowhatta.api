using DoWhatta.Platform.Data.Mediator.BaseCommands;
using DoWhatta.Platform.DTO.Features.Amenitiess.Models;

namespace DoWhatta.API.Product.Apps.Konnet.Features.Amenitiess.Command
    {
        public record DeleteAmenitiesCommand(long Id) : BaseDeleteCommand<long>(Id);
    }