    using AutoMapper;
    using DoWhatta.Platform.Data.Mediator.Handlers;
    using DoWhatta.Platform.DTO.Features.Webhookss.Models;
    using DoWhatta.Platform.Entities;
    using DoWhatta.API.Repositories.Interface;
    using DoWhatta.API.Features.Webhookss.Query;

    namespace DoWhatta.API.Features.Webhookss.Handler
    {
        public class FindAllWebhooksHandler(IMapper mapper, IWebhooksRepository webhooksRepository)
            : FindAllHandler<FindAllWebhooksQuery, WebhooksResponse, Webhooks, IWebhooksRepository>(mapper, webhooksRepository);
    }