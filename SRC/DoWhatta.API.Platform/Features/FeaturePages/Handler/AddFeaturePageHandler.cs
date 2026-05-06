using AutoMapper;
using DoWhatta.API.Data.Repositories.Interface;
using DoWhatta.API.Features.FeaturePages.Command;
using DoWhatta.API.Features.Products.Command;
using DoWhatta.Platform.Data.Mediator.Handlers;
using DoWhatta.Platform.DTO.Features.FeaturePage;
using DoWhatta.Platform.DTO.Features.FeaturePage.Models;
using DoWhatta.Platform.DTO.Features.Products.Models;
using DoWhatta.Platform.Entities;

namespace DoWhatta.API.Features.FeaturePages.Handler
{
    public class AddFeaturePageHandler(IMapper mapper, IFeaturePageRepository featurePageRepository)
        : BaseAddHandler<AddFeaturePageCommand, AddFeaturePageRequest, FeaturePage, IFeaturePageRepository, FeaturePageResponse>(mapper, featurePageRepository);

    public class UpdateFeaturePageHandler(IMapper mapper, IFeaturePageRepository featurePageRepository)
        : BaseUpdateHandler<UpdateFeaturePageCommand, AddFeaturePageRequest, FeaturePage, IFeaturePageRepository, FeaturePageResponse>(mapper, featurePageRepository);
}