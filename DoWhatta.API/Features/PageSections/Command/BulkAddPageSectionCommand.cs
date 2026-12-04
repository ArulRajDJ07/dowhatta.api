using DoWhatta.Platform.Data.Mediator.BaseCommands;
using DoWhatta.Platform.DTO.Features.PageField;
using DoWhatta.Platform.DTO.Features.PageField.Models;
using DoWhatta.Platform.DTO.Features.PageSections.Models;

namespace DoWhatta.API.Features.PageSections.Command
{
    public record BulkAddPageSectionCommand(BulkPageSectionRequest bulkPageSectionRequest)
           : BaseAddCommand<BulkPageSectionRequest, int>(bulkPageSectionRequest);
}
