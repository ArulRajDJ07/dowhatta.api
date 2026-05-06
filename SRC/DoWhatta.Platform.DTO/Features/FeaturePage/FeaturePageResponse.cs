using DoWhatta.Platform.DTO.Features.PageField.Models;
using DoWhatta.Platform.DTO.Features.PageSections.Models;
using DoWhatta.Platform.DTO.Features.ProductFeatures;
using DoWhatta.Platform.DTO.Features.ProductFeatures.Models;
using DoWhatta.Platform.DTO.Model;
using DoWhatta.Platform.Entities;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace DoWhatta.Platform.DTO.Features.FeaturePage.Models
{
    public class FeaturePageResponse : BaseModel
    {
        public int FeaturePageId { get; set; }
        public int ProductId { get; set; }
        public string? Slug { get; set; }
        public string PageTitle { get; set; }
        public string EntityName { get; set; }
        public string? Description { get; set; }
        public int ProductFeatureId { get; set; }
        public string? SaveConfigJson { get; set; }
        public string? WorkflowJson { get; set; }
        public int DisplayOrder { get; set; }
        public bool IsVisible { get; set; } = true;
        public int? LayoutTemplate { get; set; }
        public bool IsPublic { get; set; } = false;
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
        public ProductFeatureResponse Feature { get; set; }
        public List<PageFieldResponse> Fields { get; set; }
        public List<PageSectionResponse> Sections { get; set; }
    }
}
