    using AutoMapper;
    using DoWhatta.Platform.Data.Mediator.Handlers;
    using DoWhatta.Platform.DTO.Features.Events.Models;
    using DoWhatta.Platform.Entities;
    using DoWhatta.API.Repositories.Interface;
    using DoWhatta.API.Features.Events.Command;
    using DoWhatta.API.Features.Events.Query;

namespace DoWhatta.API.Features.Events.Handler
    {
        public class FindAllEventHandler(IMapper mapper, IEventRepository eventRepository)
            : FindAllHandler<FindAllEventQuery, EventResponse, Event, IEventRepository>(mapper, eventRepository);
    }