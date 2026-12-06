using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations.Schema;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace DoWhatta.Platform.Entities
{
    public class FeaturePage : BaseEntity, ISoftDeletable
    {
        public bool IsDeleted { get; set; }

        public int ProductFeatureId { get; set; }
        public string? Slug { get; set; }
        public string PageTitle { get; set; }
        public string? Description { get; set; }
        public string EntityName { get; set; }     
        public int DisplayOrder { get; set; }
        public bool IsVisible { get; set; } = true;
        public int? LayoutTemplate { get; set; }
        public bool IsPublic { get; set; } = false;
        public string? SaveConfigJson { get; set; }
        public string? WorkflowJson { get; set; }
        public bool ShowInMenu { get; set; } = true;
        public string? Version { get; set; }
        public string? AccessRoles { get; set; }
        public string? MetaTitle { get; set; }
        public string? MetaDescription { get; set; }
        public string? MetaKeywords { get; set; }
        public string? WorkflowStage { get; set; }   // e.g. "Draft", "Review", "Approved"
        public string? WorkflowStatus { get; set; }  // e.g. "InProgress", "Completed", "Rejected"
        public bool RequiresApproval { get; set; } = false;
        public bool IsEditableInStage { get; set; } = false;
        public int? ParentPageId { get; set; }
        public bool IsActive { get; set; } = true;
        public ProductFeature Feature { get; set; }
        public ICollection<PageSection> Sections { get; set; } 
    }
}
