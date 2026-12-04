using DoWhatta.Platform.DTO.Model;
using MediatR;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace DoWhatta.Platform.Data.Mediator.Queries
{
    public abstract record BaseFindByIdQuery<T> : IRequest<T> where T : BaseModel
    {
        protected BaseFindByIdQuery(long id)
        {
            Id = id;
        }

        public long Id { get; }
    }
}
