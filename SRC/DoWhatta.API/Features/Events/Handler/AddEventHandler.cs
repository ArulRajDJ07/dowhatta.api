    using AutoMapper;
    using DoWhatta.Platform.Data.Mediator.Handlers;
    using DoWhatta.Platform.DTO.Features.Events.Models;
    using DoWhatta.Platform.Entities;
    using DoWhatta.API.Repositories.Interface;
    using DoWhatta.API.Features.Events.Command;

    namespace DoWhatta.API.Features.Events.Handler
    {
        public class AddEventHandler(IMapper mapper, IEventRepository eventRepository)
            : BaseAddHandler<AddEventCommand, AddEventRequest, Event, IEventRepository, EventResponse>(mapper, eventRepository);
    }