using DoWhatta.API.Runtime.Context.Models;
using MediatR;

namespace DoWhatta.API.Runtime.Context.Query
{
    public record GetActiveRuntimeContextQuery(int ProductId) : IRequest<ApplicationRuntimeContextResponse>;
}
