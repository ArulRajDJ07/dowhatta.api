    using DoWhatta.Platform.Data.Mediator.Queries;
    using DoWhatta.Platform.DTO.Features.FieldControls.Models;

    namespace DoWhatta.API.Features.FieldControls.Query
    {
        public record FindAllFieldControlQuery : BaseFindAllQuery<FieldControlResponse>;
    }