using DoWhatta.Platform.DTO.Runtime.Models;
using MediatR;

namespace DoWhatta.API.Runtime.Query
{
    public sealed record BuildApplicationRuntimeContextQuery(long? OrganizationId, long? ProductId) : IRequest<ApplicationRuntimeContextDto>;
}
