using AutoMapper;
using DoWhatta.API.Product.Apps.Konnet.Features.Events.Command;
using DoWhatta.API.Product.Data.Konnet.Repositories.Interfaces;
using DoWhatta.Platform.Entities;
using MediatR;

namespace DoWhatta.API.Product.Apps.Konnet.Features.Events.Handler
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
