using AutoMapper;
using DoWhatta.Platform.Data.Base;
using DoWhatta.Platform.Data.Mediator.Queries;
using DoWhatta.Platform.DTO.Model;
using DoWhatta.Platform.Entities;
using MediatR;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace DoWhatta.Platform.Data.Mediator.Handlers
{

    public class BaseFindByIdHandler<TQuery, TModel, TEntity, TRepository> : IRequestHandler<TQuery, TModel>
        where TQuery : BaseFindByIdQuery<TModel>
        where TModel : BaseModel
        where TEntity : BaseEntity
        where TRepository : IBaseRepository<TEntity>
    {
        protected readonly IMapper Mapper;
        protected readonly TRepository Repository;

        public BaseFindByIdHandler(IMapper mapper, TRepository repository)
        {
            Mapper = mapper;
            Repository = repository;
        }


        public virtual async Task<TModel> Handle(TQuery request, CancellationToken cancellationToken)
        {
            var entity = await Repository.FindByIdAsync(request.Id, cancellationToken);
            return Mapper.Map<TModel>(entity);
        }
    }
}
