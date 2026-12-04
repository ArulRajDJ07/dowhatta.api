using MediatR;

namespace DoWhatta.Platform.Data.Mediator.BaseCommands;

    public abstract record BaseDeleteCommand<TResponse>(long Id):IRequest<TResponse>;
    

