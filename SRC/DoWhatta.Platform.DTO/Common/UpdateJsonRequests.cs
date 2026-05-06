using DoWhatta.Platform.DTO.Model;

namespace DoWhatta.Platform.DTO.Common
{
    public class UpdateWorkflowJsonRequest : BaseModel
    {
        public string? WorkflowJson { get; set; }
    }

    public class UpdateSaveConfigJsonRequest : BaseModel
    {
        public string? SaveConfigJson { get; set; }
    }
}
