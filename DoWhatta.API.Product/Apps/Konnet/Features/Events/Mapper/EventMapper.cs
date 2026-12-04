using AutoMapper;
using DoWhatta.Platform.DTO.Features.Events.Models;
using DoWhatta.Platform.Entities;

namespace DoWhatta.API.Product.Apps.Konnet.Features.Events.Mapper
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