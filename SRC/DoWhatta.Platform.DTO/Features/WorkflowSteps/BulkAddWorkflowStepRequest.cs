    using System.ComponentModel.DataAnnotations;
    namespace DoWhatta.Platform.DTO.Features.WorkflowSteps.Models
    {
        public class BulkAddWorkflowStepRequest  
        {
           public ICollection<AddWorkflowStepRequest> workflowStepList { get; set; }
        }
    }