using DoWhatta.Platform.Data.Base;
using DoWhatta.Platform.Data.Mediator.BaseCommands;
using MediatR;

namespace DoWhatta.Platform.Data.Mediator.Handlers
{
    /// <summary>
    /// Deletes the entity with the command's Id through <see cref="IBaseRepository{TEntity}.DeleteAsync"/>
    /// (soft delete for <c>ISoftDeletable</c> entities) and returns that Id. A missing or already deleted
    /// entity throws <see cref="KeyNotFoundException"/>, which the API returns as 404.
    /// </summary>
    public abstract class BaseDeleteHandler<TCommand, TEntity, TRepository>(TRepository Repository) : IRequestHandler<TCommand, long>
        where TCommand : BaseDeleteCommand<long>
        where TEntity : class
        where TRepository : IBaseRepository<TEntity>
    {
        public virtual async Task<long> Handle(TCommand request, CancellationToken cancellationToken)
        {
            var entity = await Repository.FindByIdAsync(request.Id, cancellationToken)
                ?? throw new KeyNotFoundException($"Entity with ID {request.Id} not found.");

            await Repository.DeleteAsync(entity, cancellationToken);
            return request.Id;
        }
    }
}
