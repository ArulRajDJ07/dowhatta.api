using DoWhatta.Platform.Data.Mediator.BaseCommands;
using DoWhatta.Platform.DTO.Features.PageField;
using DoWhatta.Platform.DTO.Features.PageField.Models;

namespace DoWhatta.API.Features.PageFields.Command
{
    public record AddPageFieldCommand(AddPageFieldRequest pageFieldRequest): BaseAddCommand<AddPageFieldRequest, PageFieldResponse>(pageFieldRequest);
    
    public record UpdatePageFieldCommand(AddPageFieldRequest pageFieldRequest): BaseUpdateCommand<AddPageFieldRequest, PageFieldResponse>(pageFieldRequest);
}