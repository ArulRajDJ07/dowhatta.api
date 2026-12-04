using AutoMapper;
using DoWhatta.Platform.Data.Base;
using DoWhatta.Platform.Data.Mediator.BaseCommands;
using MediatR;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace DoWhatta.Platform.Data.Mediator.Handlers
{
    public abstract class BaseDeleteHandler<TCommand, TRequest, TEntity, TRepository>(IMapper Mapper, TRepository Repository) : IRequestHandler<BaseDeleteCommand<bool>, bool>
       where TEntity : class
       where TRepository : IBaseRepository<TEntity>
    {
        public virtual async Task<bool> Handle(BaseDeleteCommand<bool> request, CancellationToken cancellationToken)
        {
            try
            {
                TEntity entity = await Repository.FindByIdAsync(request.Id);
                if (entity != null)
                {
                    await Repository.DeleteAsync(entity, cancellationToken);
                    return true;
                }
                else
                    return false;
            }
            catch (Exception)
            {
                throw;
            }
        }
    }
}
