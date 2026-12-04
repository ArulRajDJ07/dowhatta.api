    using DoWhatta.Platform.Data.Mediator.BaseCommands;
    using DoWhatta.Platform.DTO.Features.Webhookss.Models;

    namespace DoWhatta.API.Features.Webhookss.Command
    {
        public record DeleteWebhooksCommand(long Id) : BaseDeleteCommand<long>(Id);
    }