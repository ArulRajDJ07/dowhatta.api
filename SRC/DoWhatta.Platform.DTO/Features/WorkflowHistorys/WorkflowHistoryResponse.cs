    using DoWhatta.Platform.DTO.Model;
    namespace DoWhatta.Platform.DTO.Features.WorkflowHistorys.Models
    {
        public class WorkflowHistoryResponse : BaseModel
        {
            public int Id { get; set; }

    public int Version { get; set; }

        public DateTime Modified { get; set; }
        }
    }