using DoWhatta.Platform.Data.Mediator.BaseCommands;
using DoWhatta.Platform.DTO.Features.Events.Models;

namespace DoWhatta.API.Product.Apps.Konnet.Features.Events.Command
    {
        public record AddEventCommand(AddEventRequest eventRequest)
            : BaseAddCommand<AddEventRequest, EventResponse>(eventRequest);
        
        public record UpdateEventCommand(AddEventRequest eventRequest)
            : BaseUpdateCommand<AddEventRequest, EventResponse>(eventRequest);
    }