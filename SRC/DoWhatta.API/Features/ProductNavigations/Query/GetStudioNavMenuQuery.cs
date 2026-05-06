
using MediatR;
using DoWhatta.Platform.DTO.Features.ProductNavigations.Models;

namespace DoWhatta.API.Features.ProductNavigations.Query
{
    public record GetStudioNavMenuQuery(int ProductId) : IRequest<NavMenu>;
}
