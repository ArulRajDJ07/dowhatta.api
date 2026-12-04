using AutoMapper;
using DoWhatta.Platform.Data.Mediator.Handlers;
using DoWhatta.Platform.DTO.Features.FieldControls.Models;
using DoWhatta.Platform.Entities;
using DoWhatta.API.Repositories.Interface;
using DoWhatta.API.Features.FieldControls.Command;

namespace DoWhatta.API.Features.FieldControls.Handler
{
    public class AddFieldControlHandler(IMapper mapper, IFieldControlRepository fieldControlRepository)
        : BaseAddHandler<AddFieldControlCommand, AddFieldControlRequest, FieldControl, IFieldControlRepository, FieldControlResponse>(mapper, fieldControlRepository);
    
    public class UpdateFieldControlHandler(IMapper mapper, IFieldControlRepository fieldControlRepository)
        : BaseUpdateHandler<UpdateFieldControlCommand, AddFieldControlRequest, FieldControl, IFieldControlRepository, FieldControlResponse>(mapper, fieldControlRepository);
}