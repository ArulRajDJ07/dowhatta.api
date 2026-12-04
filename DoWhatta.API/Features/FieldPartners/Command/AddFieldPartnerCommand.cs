    using DoWhatta.Platform.Data.Mediator.BaseCommands;
    using DoWhatta.Platform.DTO.Features.FieldPartners.Models;

    namespace DoWhatta.API.Features.FieldPartners.Command
    {
        public record AddFieldPartnerCommand(AddFieldPartnerRequest fieldPartnerRequest)
            : BaseAddCommand<AddFieldPartnerRequest, FieldPartnerResponse>(fieldPartnerRequest);
    }