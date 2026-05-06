    using DoWhatta.Platform.Data.Mediator.Queries;
    using DoWhatta.Platform.DTO.Features.Events.Models;

    namespace DoWhatta.API.Features.Events.Query
    {
        public record FindAllEventQuery : BaseFindAllQuery<EventResponse>;
    }