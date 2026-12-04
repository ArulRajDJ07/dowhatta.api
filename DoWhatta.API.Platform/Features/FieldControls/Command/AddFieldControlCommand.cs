using DoWhatta.Platform.Data.Mediator.BaseCommands;
using DoWhatta.Platform.DTO.Features.FieldControls.Models;

namespace DoWhatta.API.Features.FieldControls.Command
{
    public record AddFieldControlCommand(AddFieldControlRequest fieldControlRequest)
        : BaseAddCommand<AddFieldControlRequest, FieldControlResponse>(fieldControlRequest);
    
    public record UpdateFieldControlCommand(AddFieldControlRequest fieldControlRequest)
        : BaseUpdateCommand<AddFieldControlRequest, FieldControlResponse>(fieldControlRequest);
}