using AutoMapper;
using DoWhatta.API.Features.Amenitiess.Command;
using DoWhatta.API.Features.Events.Command;
using DoWhatta.API.Repositories.Interface;
using DoWhatta.Platform.Entities;
using MediatR;

namespace DoWhatta.API.Features.Amenitiess.Handler
{
    public class BulkAmenitiesHandler(IMapper mapper, IAmenitiesRepository AmenitiesRepository) : IRequestHandler<BulkAddAmenitiesCommand, int>
    {

        public async Task<int> Handle(BulkAddAmenitiesCommand request, CancellationToken cancellationToken)
        {
            var amenities = request.amenitiesRequest.amenitiesList.Select(p => new Amenities
            {
                AmenityName = p.AmenityName,
                Description = p.Description,
            }).ToList();

            return await AmenitiesRepository.AddRangeAsync(amenities);
        }
    }
}
