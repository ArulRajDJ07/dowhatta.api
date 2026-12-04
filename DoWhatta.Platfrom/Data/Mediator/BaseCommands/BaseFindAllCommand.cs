using MediatR;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace DoWhatta.Platform.Data.Mediator.BaseCommands
{
    public abstract record BaseFindAllCommand<TRequest, TResponse>(TRequest Request) : IRequest<TResponse>;
}
