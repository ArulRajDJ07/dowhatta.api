using AutoMapper;
using DoWhatta.API.Data.Repositories.Interface;
using DoWhatta.API.Features.FeaturePages.Command;
using DoWhatta.Platform.Data.Mediator.Handlers;
using DoWhatta.Platform.DTO.Common;
using DoWhatta.Platform.DTO.Features.FeaturePage.Models;
using DoWhatta.Platform.Entities;

namespace DoWhatta.API.Features.FeaturePages.Handler
{
    public class UpdateFeaturePageWorkflowJsonHandler(IMapper mapper, IFeaturePageRepository featurePageRepository)
        : BaseUpdateHandler<UpdateFeaturePageWorkflowJsonCommand, UpdateWorkflowJsonRequest, FeaturePage, IFeaturePageRepository, FeaturePageResponse>(mapper, featurePageRepository);

    public class UpdateFeaturePageSaveConfigJsonHandler(IMapper mapper, IFeaturePageRepository featurePageRepository)
        : BaseUpdateHandler<UpdateFeaturePageSaveConfigJsonCommand, UpdateSaveConfigJsonRequest, FeaturePage, IFeaturePageRepository, FeaturePageResponse>(mapper, featurePageRepository);
}
