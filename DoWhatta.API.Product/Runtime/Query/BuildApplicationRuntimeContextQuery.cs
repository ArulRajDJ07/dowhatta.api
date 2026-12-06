using DoWhatta.Platform.DTO.Runtime.Models;
using MediatR;

namespace DoWhatta.API.Product.Runtime.Query
{
    public sealed record BuildApplicationRuntimeContextQuery(long? OrganizationId, long? ProductId, string? Platform = null) : IRequest<ApplicationRuntimeContextDto>;
}
