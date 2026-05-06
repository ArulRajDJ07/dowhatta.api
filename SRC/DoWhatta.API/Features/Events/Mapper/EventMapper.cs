    using AutoMapper;
    using DoWhatta.Platform.DTO.Features.Events.Models;
    using DoWhatta.Platform.Entities;

    namespace DoWhatta.API.Features.Events.Mapper
    {
        public class EventMapper : Profile
        {
            public EventMapper()
            {
                CreateMap<AddEventRequest, Event>();
                CreateMap<Event, EventResponse>();
            }
        }
    }