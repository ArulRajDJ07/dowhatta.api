using DoWhatta.Platform.Data.Mediator.BaseCommands;
using DoWhatta.Platform.DTO.Features.FieldPartners.Models;

namespace DoWhatta.API.Product.Apps.Konnet.Features.FieldPartners.Command
    {
        public record DeleteFieldPartnerCommand(long Id) : BaseDeleteCommand<long>(Id);
    }