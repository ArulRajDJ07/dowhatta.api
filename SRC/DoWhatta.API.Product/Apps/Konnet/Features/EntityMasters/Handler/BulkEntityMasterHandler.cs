using AutoMapper;
using DoWhatta.API.Product.Apps.Konnet.Features.EntityMasters.Command;
using DoWhatta.API.Product.Data.Konnet.Repositories.Interfaces;
using DoWhatta.Platform.Entities;
using MediatR;

namespace DoWhatta.API.Product.Apps.Konnet.Features.EntityMasters.Handler
{
    public class BulkAddEntityMasterHandler(IMapper mapper, IEntityMasterRepository entityMasterRepository) : IRequestHandler<BulkAddEntityMasterCommand, int>
    {
       
        public async Task<int> Handle(BulkAddEntityMasterCommand request, CancellationToken cancellationToken)
        {
            var entities = request.bulkentityMasterRequest.entityMasterList.Select(p => new EntityMaster
            {
                EntityName = p.EntityName,
                ProductId = p.ProductId,
                Description = p.Description,
                Status = p.Status
            }).ToList();

            return await entityMasterRepository.AddRangeAsync(entities);
        }
    }
}
