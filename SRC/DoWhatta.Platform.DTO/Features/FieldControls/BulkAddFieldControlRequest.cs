    using System.ComponentModel.DataAnnotations;
    namespace DoWhatta.Platform.DTO.Features.FieldControls.Models
    {
        public class BulkAddFieldControlRequest  
        {
           public ICollection<AddFieldControlRequest> fieldControlList { get; set; }
        }
    }