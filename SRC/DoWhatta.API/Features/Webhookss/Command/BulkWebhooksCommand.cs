    using DoWhatta.Platform.Data.Mediator.BaseCommands;
    using DoWhatta.Platform.DTO.Features.Webhookss.Models;

    namespace DoWhatta.API.Features.Webhookss.Command
    {
        public record BulkAddWebhooksCommand(BulkAddWebhooksRequest webhooksRequest)
            : BaseAddCommand<BulkAddWebhooksRequest, int>(webhooksRequest);
    }