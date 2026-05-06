using AutoMapper;
using DoWhatta.API.Data.Repositories.Interface;
using DoWhatta.API.Features.Events.Command;
using DoWhatta.API.Features.MetaModel.Command;
using DoWhatta.API.Repositories.Interface;
using DoWhatta.Platform.Entities;
using MediatR;

namespace DoWhatta.API.Features.Events.Handler
{
    public class BulkAddEventsHandler(IMapper mapper, IEventRepository eventRepository) : IRequestHandler<BulkAddEventsCommnd, int>
    {

        public async Task<int> Handle(BulkAddEventsCommnd request, CancellationToken cancellationToken)
        {
            var events = request.bulkeventRequest.Select(p => new Event
            {
                EventName = p.EventName,
                Description = p.Description,
                Category = p.Category
            }).ToList();

            return await eventRepository.AddRangeAsync(events);
        }
    }
}
