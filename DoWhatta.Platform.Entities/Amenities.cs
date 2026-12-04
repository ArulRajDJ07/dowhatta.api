    using System.Collections.Generic;
    using System.ComponentModel.DataAnnotations;
    using DoWhatta.Platform.Entities;

namespace DoWhatta.Platform.Entities
{
    public class Amenities : BaseEntity
    {
        [Required]
        public string AmenityName { get; set; }

        [Required]
        public string Description { get; set; }
    }
}