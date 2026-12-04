using AutoMapper;
using DoWhatta.API.Data.Repositories.Interface;
using DoWhatta.API.Features.MetaModel.Query;
using DoWhatta.API.Features.ProductFeatures.Query;
using DoWhatta.API.Features.Products.Query;
using DoWhatta.Platform.Data.Mediator.Handlers;
using DoWhatta.Platform.DTO.Features.MetaModel.Models;
using DoWhatta.Platform.DTO.Features.ProductFeatures.Models;
using DoWhatta.Platform.DTO.Features.Products.Models;
using DoWhatta.Platform.Entities;
using MediatR;

namespace DoWhatta.API.Features.MetaModel.Handler
{
   
    public class
    FindAllEntityMetaModelHandler(IMapper mapper, IEntityMetaModelRepository repository)
    : FindAllHandler<FindAllEntityMetaModelQuery, EntityMetaModelResponse, EntityMetaModel, IEntityMetaModelRepository>(mapper, repository);


}
