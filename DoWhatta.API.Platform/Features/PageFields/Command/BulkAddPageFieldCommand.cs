using DoWhatta.Platform.Data.Mediator.BaseCommands;
using DoWhatta.Platform.DTO.Features.PageField;
using DoWhatta.Platform.DTO.Features.PageField.Models;

namespace DoWhatta.API.Features.PageFields.Command
{
    public record BulkAddPageFieldCommand(BulkAddPageFieldRequest bulkAddPageFieldRequest)
           : BaseAddCommand<BulkAddPageFieldRequest, int>(bulkAddPageFieldRequest);
}
