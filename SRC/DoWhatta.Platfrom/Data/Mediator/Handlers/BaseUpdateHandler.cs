using AutoMapper;
using DoWhatta.Platform.Data.Base;
using DoWhatta.Platform.Data.Mediator.BaseCommands;
using DoWhatta.Platform.DTO.Model;
using MediatR;

namespace DoWhatta.Platform.Data.Mediator.Handlers
{
    public abstract class BaseUpdateHandler<TCommand, TRequest, TEntity, TRepository, TResponse>(IMapper Mapper, TRepository Repository) : IRequestHandler<TCommand, TResponse>
        where TEntity : class
        where TCommand : BaseUpdateCommand<TRequest, TResponse>
        where TRepository : IBaseRepository<TEntity>
        where TRequest : BaseModel
    {
        public virtual async Task<TResponse> Handle(TCommand request, CancellationToken cancellationToken)
        {
            try
            {
                var existingEntity = await Repository.FindByIdAsync(request.Request.Id, cancellationToken);
                if (existingEntity == null)
                {
                    throw new KeyNotFoundException($"Entity with ID {request.Request.Id} not found.");
                }
                
                Mapper.Map(request.Request, existingEntity);
                var result = await Repository.UpdateAsync(existingEntity, cancellationToken);
                return Mapper.Map<TResponse>(result);
            }
            catch (Exception)
            {
                throw;
            }
        }
    }   
}
