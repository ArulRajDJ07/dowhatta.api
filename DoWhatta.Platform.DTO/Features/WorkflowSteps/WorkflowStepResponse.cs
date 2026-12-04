    using DoWhatta.Platform.DTO.Model;
    namespace DoWhatta.Platform.DTO.Features.WorkflowSteps.Models
    {
        public class WorkflowStepResponse : BaseModel
        {
            public int Id { get; set; }

    public string Name { get; set; }

        public int CurrentStep { get; set; }

        public int PreviousStep { get; set; }

        public int NextStep { get; set; }

        public string Expression { get; set; }

        public string Action { get; set; }

        public string IfThen { get; set; }

        public string Else { get; set; }

        public bool Status { get; set; }
        }
    }