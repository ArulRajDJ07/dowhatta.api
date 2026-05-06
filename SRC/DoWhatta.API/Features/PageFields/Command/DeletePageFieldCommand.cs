using DoWhatta.Platform.Data.Mediator.BaseCommands;
using DoWhatta.Platform.DTO.Features.PageField.Models;

namespace DoWhatta.API.Features.PageSections.Command
{
    public record DeletePageFieldCommand(long Id) : BaseDeleteCommand<long>(Id);
}