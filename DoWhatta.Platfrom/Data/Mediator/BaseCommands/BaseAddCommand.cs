using MediatR;

namespace DoWhatta.Platform.Data.Mediator.BaseCommands
{
    public abstract record BaseAddCommand<TRequest,TResponse>(TRequest Request):IRequest<TResponse>;
    
}
