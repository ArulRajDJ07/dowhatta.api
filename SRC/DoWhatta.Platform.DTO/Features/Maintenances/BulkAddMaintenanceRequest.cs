    using System.ComponentModel.DataAnnotations;
    namespace DoWhatta.Platform.DTO.Features.Maintenances.Models
    {
        public class BulkAddMaintenanceRequest  
        {
           public ICollection<AddMaintenanceRequest> maintenanceList { get; set; }
        }
    }