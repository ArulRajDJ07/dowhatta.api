using AutoMapper;
using DoWhatta.Platform.Data.Mediator.Handlers;
using DoWhatta.Platform.DTO.Features.Webhookss.Models;
using DoWhatta.Platform.Entities;
using DoWhatta.API.Repositories.Interface;
using DoWhatta.API.Features.Webhookss.Command;

namespace DoWhatta.API.Features.Webhookss.Handler
{
    public class AddWebhooksHandler(IMapper mapper, IWebhooksRepository webhooksRepository)
        : BaseAddHandler<AddWebhooksCommand, AddWebhooksRequest, Webhooks, IWebhooksRepository, WebhooksResponse>(mapper, webhooksRepository);
    
    public class UpdateWebhooksHandler(IMapper mapper, IWebhooksRepository webhooksRepository)
        : BaseUpdateHandler<UpdateWebhooksCommand, AddWebhooksRequest, Webhooks, IWebhooksRepository, WebhooksResponse>(mapper, webhooksRepository);
}