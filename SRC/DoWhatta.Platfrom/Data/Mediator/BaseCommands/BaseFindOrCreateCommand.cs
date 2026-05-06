using MediatR;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace DoWhatta.Platform.Data.Mediator.BaseCommands
{
    public abstract record class BaseFindOrCreateCommand<TRequest, TResponse> : IRequest<TResponse>
    {
        protected BaseFindOrCreateCommand(TRequest model)
        {
            Model = model;
        }

        public TRequest Model { get; } = default!;
    }
}
