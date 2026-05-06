using AutoMapper;
using DoWhatta.API.Features.EntityMasters.Command;
using DoWhatta.API.Features.EntityMasters.Query;
using DoWhatta.API.Repositories.Interface;
using DoWhatta.Platform.DTO.Features.MetaModel;
using DoWhatta.Platform.DTO.Features.MetaModel.Models;
using DoWhatta.Platform.Entities;
using MediatR;
using Microsoft.Azure.Amqp.Framing;

namespace DoWhatta.API.Features.MetaModel.Handler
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
