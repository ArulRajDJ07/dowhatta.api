using AutoMapper;
using DoWhatta.Platform.Data.Base;
using DoWhatta.Platform.Data.Mediator.BaseCommands;
using MediatR;

namespace DoWhatta.Platform.Data.Mediator.Handlers
{
    public abstract class BaseAddHandler<TCommand, TRequest, TEntity, TRepository, TResponse>(IMapper Mapper, TRepository Repository) : IRequestHandler<TCommand, TResponse>
        where TEntity : class
        where TCommand: BaseAddCommand<TRequest, TResponse>
        where TRepository : IBaseRepository<TEntity>
    {
        public virtual async Task<TResponse> Handle(TCommand request, CancellationToken cancellationToken)
        {
            try
            {
                TEntity entity = Mapper.Map<TEntity>(request.Request);
                var result = await Repository.AddAsync(entity, cancellationToken);
                return Mapper.Map<TResponse>(result);
            }
            catch (Exception)
            {
                throw;
            }
        }       
    }
}
