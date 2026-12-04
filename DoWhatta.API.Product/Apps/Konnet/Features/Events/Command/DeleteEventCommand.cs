using DoWhatta.Platform.Data.Mediator.BaseCommands;
using DoWhatta.Platform.DTO.Features.Events.Models;

namespace DoWhatta.API.Product.Apps.Konnet.Features.Events.Command
    {
        public record DeleteEventCommand(long Id) : BaseDeleteCommand<long>(Id);
    }