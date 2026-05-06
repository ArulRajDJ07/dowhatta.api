    using System.ComponentModel.DataAnnotations;
    namespace DoWhatta.Platform.DTO.Features.Amenitiess.Models
    {
        public class BulkAddAmenitiesRequest  
        {
           public ICollection<AddAmenitiesRequest> amenitiesList { get; set; }
        }
    }