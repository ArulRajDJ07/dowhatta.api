using DoWhatta.Platform.Data.Mediator.Queries;
using DoWhatta.Platform.DTO.Features.PageField.Models;
using DoWhatta.Platform.DTO.Features.PageSections.Models;
using MediatR;

namespace DoWhatta.API.Features.PageFields.Query
{
    public record FindAllPageFieldQuery : BaseFindAllQuery<PageFieldResponse>;
    public record FindAllPageFieldByPageSectionQuery(int PageSectionId) : IRequest<List<PageFieldResponse>>;
    public record FindPageFieldByIDQuery(int PageFieldId, int? PageSectionId) : IRequest<PageFieldResponse>;
}