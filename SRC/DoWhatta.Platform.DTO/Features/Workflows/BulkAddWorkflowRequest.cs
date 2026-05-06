    using System.ComponentModel.DataAnnotations;
    namespace DoWhatta.Platform.DTO.Features.Workflows.Models
    {
        public class BulkAddWorkflowRequest  
        {
           public ICollection<AddWorkflowRequest> workflowList { get; set; }
        }
    }