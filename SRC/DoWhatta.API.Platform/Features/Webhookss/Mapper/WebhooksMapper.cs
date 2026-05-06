    using AutoMapper;
    using DoWhatta.Platform.DTO.Features.Webhookss.Models;
    using DoWhatta.Platform.Entities;

    namespace DoWhatta.API.Features.Webhookss.Mapper
    {
        public class WebhooksMapper : Profile
        {
            public WebhooksMapper()
            {
                CreateMap<AddWebhooksRequest, Webhooks>();
                CreateMap<Webhooks, WebhooksResponse>();
            }
        }
    }