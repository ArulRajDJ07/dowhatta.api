using DoWhatta.Platform.Data.Mediator.BaseCommands;
using DoWhatta.Platform.DTO.Features.FieldPartners.Models;

namespace DoWhatta.API.Product.Apps.Konnet.Features.FieldPartners.Command
    {
        public record AddFieldPartnerCommand(AddFieldPartnerRequest fieldPartnerRequest)
            : BaseAddCommand<AddFieldPartnerRequest, FieldPartnerResponse>(fieldPartnerRequest);
        
        public record UpdateFieldPartnerCommand(AddFieldPartnerRequest fieldPartnerRequest)
            : BaseUpdateCommand<AddFieldPartnerRequest, FieldPartnerResponse>(fieldPartnerRequest);
    }