using MediatR;
using Microsoft.AspNetCore.Mvc.RazorPages;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using DoWhatta.Platform.DTO.Model;

namespace DoWhatta.Platform.Data.Mediator.Queries
{
    public abstract record BaseFindAllQuery<T> : IRequest<List<T>> where T : BaseModel
    {
    }
}
