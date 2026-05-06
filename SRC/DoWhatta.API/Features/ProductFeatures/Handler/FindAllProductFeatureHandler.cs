using AutoMapper;
using DoWhatta.API.Data.Repositories.Interface;
using DoWhatta.API.Features.ProductFeatures.Query;
using DoWhatta.API.Features.Products.Command;
using DoWhatta.API.Features.Products.Query;
using DoWhatta.API.Features.User.Query;
using DoWhatta.Platform.Data.Mediator.Handlers;
using DoWhatta.Platform.DTO.Features.ProductFeatures.Models;
using DoWhatta.Platform.DTO.Features.Products.Models;
using DoWhatta.Platform.DTO.Features.User.Models;
using DoWhatta.Platform.Entities;
namespace DoWhatta.API.Features.ProductFeatures.Handler
{
   
    public class
    FindAllProductFeatureHandler(IMapper mapper, IProductFeatureRepository repository)
    : FindAllHandler<FindAllProductFeaturesQuery,ProductFeatureResponse,ProductFeature , IProductFeatureRepository>(mapper, repository);

}
