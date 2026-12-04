    using DoWhatta.Platform.DTO.Model;
    namespace DoWhatta.Platform.DTO.Features.Workflows.Models
    {
        public class WorkflowResponse : BaseModel
        {
            public int Id { get; set; }

    public string Name { get; set; }

        public bool Status { get; set; }

        public int Step { get; set; }
        }
    }