using AutoMapper;
using DoWhatta.API.Product.Apps.Konnet.Features.Events.Query;
using DoWhatta.API.Product.Data.Konnet.Repositories.Interfaces;
using DoWhatta.Platform.Data.Mediator.Handlers;
using DoWhatta.Platform.DTO.Features.Events.Models;
using DoWhatta.Platform.Entities;

namespace DoWhatta.API.Product.Apps.Konnet.Features.Events.Handler
    {
        public class FindAllEventHandler(IMapper mapper, IEventRepository eventRepository)
            : FindAllHandler<FindAllEventQuery, EventResponse, Event, IEventRepository>(mapper, eventRepository);
    }