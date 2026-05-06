using AutoMapper;
using DoWhatta.API.Data.Repositories.Interface;
using DoWhatta.API.Features.PageFields.Command;
using DoWhatta.Platform.Data.Mediator.Handlers;
using DoWhatta.Platform.DTO.Features.PageField;
using DoWhatta.Platform.DTO.Features.PageField.Models;
using DoWhatta.Platform.Entities;

namespace DoWhatta.API.Features.PageFields.Handler
{
    public class AddPageFieldHandler(IMapper mapper, IPageFieldRepository pageFieldRepository)
        : BaseAddHandler<AddPageFieldCommand, AddPageFieldRequest, PageField, IPageFieldRepository, PageFieldResponse>(mapper, pageFieldRepository);
    
    public class UpdatePageFieldHandler(IMapper mapper, IPageFieldRepository pageFieldRepository)
        : BaseUpdateHandler<UpdatePageFieldCommand, AddPageFieldRequest, PageField, IPageFieldRepository, PageFieldResponse>(mapper, pageFieldRepository);
}