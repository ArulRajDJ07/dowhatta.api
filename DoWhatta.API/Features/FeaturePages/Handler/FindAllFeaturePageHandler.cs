using AutoMapper;
using DoWhatta.API.Data.Repositories.Interface;
using DoWhatta.API.Features.FeaturePages.Command;
using DoWhatta.API.Features.FeaturePages.Query;
using DoWhatta.API.Features.ProductFeatures.Query;
using DoWhatta.API.Features.Products.Command;
using DoWhatta.Platform.Data.Mediator.Handlers;
using DoWhatta.Platform.DTO.Features.FeaturePage;
using DoWhatta.Platform.DTO.Features.FeaturePage.Models;
using DoWhatta.Platform.DTO.Features.ProductFeatures.Models;
using DoWhatta.Platform.DTO.Features.Products.Models;
using DoWhatta.Platform.Entities;

namespace DoWhatta.API.Features.FeaturePages.Handler
{
    public class FindAllFeaturePagesHandler(IMapper mapper, IFeaturePageRepository repository)
    : FindAllHandler<FindAllFeaturePageQuery, FeaturePageResponse, FeaturePage, IFeaturePageRepository>(mapper, repository);

}