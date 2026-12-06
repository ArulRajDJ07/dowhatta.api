using DoWhatta.Platform.Entities;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Linq.Expressions;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace DoWhatta.Platform.Data.Base
{
    public abstract class BaseRepository<TEntity>(ApplicationDbContext applicationDbContext) : IBaseRepository<TEntity> where TEntity : class
    {
        public ApplicationDbContext ApplicationDbContext { get; } = applicationDbContext;

        public DbSet<TEntity> DbSet = applicationDbContext.Set<TEntity>();

        public async Task<TEntity> AddAsync(TEntity entity, CancellationToken cancellationToken = default)
        {
            var response = await DbSet.AddAsync(entity);
            await ApplicationDbContext.SaveChangesAsync();
            return response.Entity;
        }

        /// <summary>
        /// Soft-deletes an <see cref="ISoftDeletable"/> entity (sets IsDeleted, keeps the row); removes any other entity.
        /// </summary>
        public async Task DeleteAsync(TEntity entity, CancellationToken cancellationToken = default)
        {
            if (entity is ISoftDeletable softDeletable)
            {
                softDeletable.IsDeleted = true;
                DbSet.Update(entity);
            }
            else
            {
                DbSet.Remove(entity);
            }

            await ApplicationDbContext.SaveChangesAsync(cancellationToken);
        }

        public async Task<IEnumerable<TEntity>> FindAllAsync(Expression<Func<TEntity, bool>> expression, CancellationToken cancellationToken = default)
        {
            return await DbSet.Where(expression).AsNoTracking().ToListAsync();
        }

        public async Task<IEnumerable<TEntity>> FindAllAsync(CancellationToken cancellationToken = default)
        {
            return await DbSet.AsNoTracking().ToListAsync();
        }

        public async Task<TEntity> FindByIdAsync(long ID, CancellationToken cancellation = default)
        {
            return await DbSet.FindAsync(new object[] { (int)ID }, cancellation);
        }

        public Task<TEntity> FindorAddSync(Expression<Func<TEntity, bool>> expression, TEntity entity, CancellationToken cancellationToken = default)
        {
            throw new NotImplementedException();
        }

        public async Task<TEntity> UpdateAsync(TEntity entity, CancellationToken cancellationToken = default)
        {
            var response = DbSet.Update(entity);
            await ApplicationDbContext.SaveChangesAsync();
            return response.Entity;
        }
    }
}
