    using DoWhatta.Platform.Data.Mediator.Queries;
    using DoWhatta.Platform.DTO.Features.Webhookss.Models;

    namespace DoWhatta.API.Features.Webhookss.Query
    {
        public record FindAllWebhooksQuery : BaseFindAllQuery<WebhooksResponse>;
    }