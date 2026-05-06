using DoWhatta.Platform.Data.Mediator.BaseCommands;
using DoWhatta.Platform.DTO.Features.Events.Models;
using DoWhatta.Platform.DTO.Features.MetaModel;

namespace DoWhatta.API.Product.Apps.Konnet.Features.Events.Command
{
    public record BulkAddEventsCommnd(List<AddEventRequest> bulkeventRequest)
       : BaseAddCommand<List<AddEventRequest>, int>(bulkeventRequest);
}
