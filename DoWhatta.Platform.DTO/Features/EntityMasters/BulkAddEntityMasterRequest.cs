    using System.ComponentModel.DataAnnotations;
    namespace DoWhatta.Platform.DTO.Features.EntityMasters.Models
    {
        public class BulkAddEntityMasterRequest  
        {
           public ICollection<AddEntityMasterRequest> entityMasterList { get; set; }
        }
    }