using AutoMapper;
using DoWhatta.API.Product.Data.Konnet.Repositories.Interfaces;
using DoWhatta.Platform.Data.Mediator.BaseCommands;
using DoWhatta.Platform.Data.Mediator.Handlers;
using DoWhatta.Platform.Data.Mediator.Queries;
using DoWhatta.Platform.DTO.Features.PromotionPosts.Models;
using DoWhatta.Platform.Entities;

namespace DoWhatta.API.Product.Apps.Konnet.Features.PromotionPosts
{
    public record FindAllPromotionPostQuery : BaseFindAllQuery<PromotionPostResponse>;

    public record AddPromotionPostCommand(AddPromotionPostRequest Request)
        : BaseAddCommand<AddPromotionPostRequest, PromotionPostResponse>(Request);

    public record UpdatePromotionPostCommand(AddPromotionPostRequest Request)
        : BaseUpdateCommand<AddPromotionPostRequest, PromotionPostResponse>(Request);

    public class FindAllPromotionPostHandler(IMapper mapper, IPromotionPostRepository repository)
        : FindAllHandler<FindAllPromotionPostQuery, PromotionPostResponse, PromotionPost, IPromotionPostRepository>(mapper, repository);

    public class AddPromotionPostHandler(IMapper mapper, IPromotionPostRepository repository)
        : BaseAddHandler<AddPromotionPostCommand, AddPromotionPostRequest, PromotionPost, IPromotionPostRepository, PromotionPostResponse>(mapper, repository);

    public class UpdatePromotionPostHandler(IMapper mapper, IPromotionPostRepository repository)
        : BaseUpdateHandler<UpdatePromotionPostCommand, AddPromotionPostRequest, PromotionPost, IPromotionPostRepository, PromotionPostResponse>(mapper, repository);

    public class PromotionPostMapper : Profile
    {
        public PromotionPostMapper()
        {
            // OrganizationId is never taken from the request; the DbContext sets it from the token.
            CreateMap<AddPromotionPostRequest, PromotionPost>().ForMember(d => d.OrganizationId, o => o.Ignore());
            CreateMap<PromotionPost, PromotionPostResponse>();
        }
    }
}
