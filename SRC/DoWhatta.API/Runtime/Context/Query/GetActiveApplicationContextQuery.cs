using MediatR;
using System.Text.Json;

namespace DoWhatta.API.Runtime.Context.Query
{
    public record GetActiveApplicationContextQuery(int ProductId) : IRequest<JsonDocument>;
}
