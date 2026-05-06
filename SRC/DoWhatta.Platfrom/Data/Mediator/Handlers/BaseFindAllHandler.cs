using AutoMapper;
using DoWhatta.Platform.Data.Base;
using DoWhatta.Platform.Data.Mediator.BaseCommands;
using DoWhatta.Platform.Data.Mediator.Queries;
using DoWhatta.Platform.DTO.Model;
using DoWhatta.Platform.Entities;
using MediatR;
using Microsoft.AspNetCore.Mvc.RazorPages;
using static Microsoft.EntityFrameworkCore.DbLoggerCategory;

namespace DoWhatta.Platform.Data.Mediator.Handlers
{
    public class FindAllHandler<TQuery, TModel, TEntity, TRepository> : IRequestHandler<TQuery, List<TModel>>
      where TQuery : BaseFindAllQuery<TModel>
      where TModel : BaseModel
      where TEntity : BaseEntity
      where TRepository : IBaseRepository<TEntity>
    {
        protected readonly IMapper Mapper;
        protected readonly TRepository Repository;

        public FindAllHandler(IMapper mapper, TRepository repository)
        {
            Mapper = mapper;
            Repository = repository;
        }

        public virtual async Task<List<TModel>> Handle(TQuery request, CancellationToken cancellationToken)
        {
            var entities = await Repository.FindAllAsync(cancellationToken);
            return Mapper.Map<List<TModel>>(entities);
        }
    }

}
