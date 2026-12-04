using MediatR;
using DoWhatta.API.Studio.Publishing.Models;

namespace DoWhatta.API.Studio.Publishing.Command
{
    public record PublishApplicationContextCommand(int ProductId) : IRequest<PublishApplicationContextResponse>;
}
