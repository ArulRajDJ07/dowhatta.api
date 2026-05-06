using AutoMapper;
using DoWhatta.API.Data.Repositories.Interface;
using DoWhatta.API.Features.PageFields.Query;
using DoWhatta.Platform.Data.Mediator.Handlers;
using DoWhatta.Platform.DTO.Features.PageField.Models;
using DoWhatta.Platform.Entities;

namespace DoWhatta.API.Features.PageFields.Handler
{
        public class FindAllPageFieldHandler(IMapper mapper, IPageFieldRepository pageFieldRepository)
           : FindAllHandler<FindAllPageFieldQuery, PageFieldResponse, PageField, IPageFieldRepository>(mapper, pageFieldRepository);
}
