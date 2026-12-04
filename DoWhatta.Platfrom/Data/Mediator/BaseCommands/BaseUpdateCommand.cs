using MediatR;

namespace DoWhatta.Platform.Data.Mediator.BaseCommands
{
    public abstract record BaseUpdateCommand<TRequest,TResponse>(TRequest Request):IRequest<TResponse>;
    
}
