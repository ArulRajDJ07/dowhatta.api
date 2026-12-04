    using AutoMapper;
    using DoWhatta.Platform.Data.Mediator.Handlers;
    using DoWhatta.Platform.DTO.Features.FieldControls.Models;
    using DoWhatta.Platform.Entities;
    using DoWhatta.API.Repositories.Interface;
    using DoWhatta.API.Features.FieldControls.Query;

    namespace DoWhatta.API.Features.FieldControls.Handler
    {
        public class FindAllFieldControlHandler(IMapper mapper, IFieldControlRepository fieldControlRepository)
            : FindAllHandler<FindAllFieldControlQuery, FieldControlResponse, FieldControl, IFieldControlRepository>(mapper, fieldControlRepository);
    }