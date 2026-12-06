using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations.Schema;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace DoWhatta.Platform.Entities
{
    public class ProductFeature : BaseEntity, ISoftDeletable
    {
        public bool IsDeleted { get; set; }

        public int ProductId { get; set; }
        public string? FeatureName { get; set; }
        public string? FeatureMenu { get; set; }
        public string? Description { get; set; }
        public string? FeatureCode { get; set; }
        public string? FeatureType { get; set; }
        public string? DefaultValue { get; set; }      
        public string? DefaultRoute { get; set; }
        public int DefaultPageId { get; set; }
        public string? WorkflowJson { get; set; }
        public bool IsCustomizable { get; set; } = false;
        public int FeatureOrder { get; set; } = 0;
        public bool? HasFeatureMenu { get; set; }
        public bool IsActive { get; set; } = true;
        public Product Product { get; set; }
        public ICollection<FeaturePage> Pages { get; set; }

    }
}
