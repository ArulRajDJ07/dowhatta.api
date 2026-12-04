    using DoWhatta.Platform.Data.Mediator.BaseCommands;
    using DoWhatta.Platform.DTO.Features.Webhookss.Models;

    namespace DoWhatta.API.Features.Webhookss.Command
    {
        public record AddWebhooksCommand(AddWebhooksRequest webhooksRequest)
            : BaseAddCommand<AddWebhooksRequest, WebhooksResponse>(webhooksRequest);
        
        public record UpdateWebhooksCommand(AddWebhooksRequest webhooksRequest)
            : BaseUpdateCommand<AddWebhooksRequest, WebhooksResponse>(webhooksRequest);
    }