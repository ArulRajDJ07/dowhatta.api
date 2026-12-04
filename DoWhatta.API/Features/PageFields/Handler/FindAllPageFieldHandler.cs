using AutoMapper;
using DoWhatta.API.Data.Repositories.Interface;
using DoWhatta.API.Features.Amenitiess.Query;
using DoWhatta.API.Features.PageFields.Query;
using DoWhatta.API.Repositories.Interface;
using DoWhatta.Platform.Data.Mediator.Handlers;
using DoWhatta.Platform.DTO.Features.Amenitiess.Models;
using DoWhatta.Platform.DTO.Features.PageField.Models;
using DoWhatta.Platform.Entities;

namespace DoWhatta.API.Features.PageFields.Handler
{
        public class FindAllPageFieldHandler(IMapper mapper, IPageFieldRepository pageFieldRepository)
           : FindAllHandler<FindAllPageFieldQuery, PageFieldResponse, PageField, IPageFieldRepository>(mapper, pageFieldRepository);
}
