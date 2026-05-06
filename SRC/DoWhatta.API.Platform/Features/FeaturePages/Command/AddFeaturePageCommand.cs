using DoWhatta.Platform.Data.Mediator.BaseCommands;
using DoWhatta.Platform.DTO.Features.FeaturePage;
using DoWhatta.Platform.DTO.Features.FeaturePage.Models;

namespace DoWhatta.API.Features.FeaturePages.Command
{
    public record AddFeaturePageCommand(AddFeaturePageRequest featurePageRequest): BaseAddCommand<AddFeaturePageRequest, FeaturePageResponse>(featurePageRequest);
    
    public record UpdateFeaturePageCommand(AddFeaturePageRequest featurePageRequest): BaseUpdateCommand<AddFeaturePageRequest, FeaturePageResponse>(featurePageRequest);
}