    using DoWhatta.Platform.Data.Mediator.Queries;
    using DoWhatta.Platform.DTO.Features.PageSections.Models;
using DoWhatta.Platform.DTO.Features.ProductFeatures.Models;
using MediatR;

namespace DoWhatta.API.Features.PageSections.Query
{
    public record FindAllPageSectionsQuery : BaseFindAllQuery<PageSectionResponse>;
    public record FindAllPageSectionsByPageQuery(int PageId) : IRequest<List<PageSectionResponse>>;
    public record FindPageSectionByIDQuery(int PageSectionId, int? PageId) : IRequest<PageSectionResponse>;


}