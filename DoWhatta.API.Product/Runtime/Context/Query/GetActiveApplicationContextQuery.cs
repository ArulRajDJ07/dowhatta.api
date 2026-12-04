using MediatR;
using System.Text.Json;

namespace DoWhatta.API.Product.Runtime.Context.Query
{
    public record GetActiveApplicationContextQuery(int ProductId) : IRequest<JsonDocument>;
}
