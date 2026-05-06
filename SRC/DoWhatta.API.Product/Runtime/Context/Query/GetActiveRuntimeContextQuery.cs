using DoWhatta.API.Product.Runtime.Context.Models;
using MediatR;

namespace DoWhatta.API.Product.Runtime.Context.Query
{
    public record GetActiveRuntimeContextQuery(int ProductId) : IRequest<ApplicationRuntimeContextResponse>;
}
