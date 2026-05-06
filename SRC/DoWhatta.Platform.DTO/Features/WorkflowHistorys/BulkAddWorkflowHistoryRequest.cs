    using System.ComponentModel.DataAnnotations;
    namespace DoWhatta.Platform.DTO.Features.WorkflowHistorys.Models
    {
        public class BulkAddWorkflowHistoryRequest  
        {
           public ICollection<AddWorkflowHistoryRequest> workflowHistoryList { get; set; }
        }
    }