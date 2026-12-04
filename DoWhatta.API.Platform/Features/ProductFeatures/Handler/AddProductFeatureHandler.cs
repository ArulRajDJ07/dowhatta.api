using AutoMapper;
using DoWhatta.API.Data.Repositories.Interface;
using DoWhatta.API.Features.ProductFeatures.Command;
using DoWhatta.Platform.Data.Mediator.Handlers;
using DoWhatta.Platform.DTO.Features.ProductFeatures.Models;
using DoWhatta.Platform.Entities;

namespace DoWhatta.API.Features.ProductFeatures.Handler
{
    public class AddProductFeatureHandler(IMapper mapper, IProductFeatureRepository productRepository) 
        : BaseAddHandler<AddProductFeatureCommand, AddProductFeatureRequest, ProductFeature, IProductFeatureRepository, ProductFeatureResponse>(mapper, productRepository);


    public class UpdateProductFeatureHandler(IMapper mapper, IProductFeatureRepository productRepository)
      : BaseUpdateHandler<UpdateProductFeatureCommand, AddProductFeatureRequest, ProductFeature, IProductFeatureRepository, ProductFeatureResponse>(mapper, productRepository);

}    