using AutoMapper;
using DoWhatta.API.Data.Repositories.Interface;
using DoWhatta.API.Features.MetaModel.Command;
using DoWhatta.API.Features.Products.Command;
using DoWhatta.Platform.Data.Mediator.Handlers;
using DoWhatta.Platform.DTO.Features.MetaModel.Models;
using DoWhatta.Platform.DTO.Features.Products.Models;
using DoWhatta.Platform.Entities;

namespace DoWhatta.API.Features.MetaModel.Handler
{
    public class AddEntityMetaModelHandler(IMapper mapper, IEntityMetaModelRepository EntityMetaModelRepository)
    : BaseAddHandler<AddEntityMetaModelCommand, AddEntityMetaModelRequest, EntityMetaModel, IEntityMetaModelRepository, EntityMetaModelResponse>(mapper,EntityMetaModelRepository);

}
