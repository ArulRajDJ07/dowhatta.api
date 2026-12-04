using AutoMapper;
using DoWhatta.API.Data.Repositories.Interface;
using DoWhatta.API.Features.ProductFeatures.Command;
using DoWhatta.Platform.Data.Mediator.Handlers;
using DoWhatta.Platform.DTO.Common;
using DoWhatta.Platform.DTO.Features.ProductFeatures.Models;
using DoWhatta.Platform.Entities;

namespace DoWhatta.API.Features.ProductFeatures.Handler
{
    public class UpdateProductFeatureWorkflowJsonHandler(IMapper mapper, IProductFeatureRepository productFeatureRepository)
        : BaseUpdateHandler<UpdateProductFeatureWorkflowJsonCommand, UpdateWorkflowJsonRequest, ProductFeature, IProductFeatureRepository, ProductFeatureResponse>(mapper, productFeatureRepository);
}
