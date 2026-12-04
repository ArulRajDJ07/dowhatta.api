using AutoMapper;
using DoWhatta.Platform.Data.Mediator.Handlers;
using DoWhatta.Platform.DTO.Features.Events.Models;
using DoWhatta.Platform.Entities;
using DoWhatta.API.Product.Apps.Konnet.Features.Events.Command;
using DoWhatta.API.Product.Data.Konnet.Repositories.Interfaces;

namespace DoWhatta.API.Product.Apps.Konnet.Features.Events.Handler
    {
        public class AddEventHandler(IMapper mapper, IEventRepository eventRepository)
            : BaseAddHandler<AddEventCommand, AddEventRequest, Event, IEventRepository, EventResponse>(mapper, eventRepository);
        
        public class UpdateEventHandler(IMapper mapper, IEventRepository eventRepository)
            : BaseUpdateHandler<UpdateEventCommand, AddEventRequest, Event, IEventRepository, EventResponse>(mapper, eventRepository);
    }