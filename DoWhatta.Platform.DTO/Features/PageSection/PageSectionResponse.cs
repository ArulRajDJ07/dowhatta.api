using DoWhatta.Platform.DTO.Features.FeaturePage.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using DoWhatta.Platform.DTO.Features.PageField.Models;
using DoWhatta.Platform.DTO.Model;

namespace DoWhatta.Platform.DTO.Features.PageSections.Models
{
    public class PageSectionResponse : BaseModel
    {
        public int PageSectionId { get; set; }
        public int FeaturePageId { get; set; }
        public string PageTitle { get; set; }
        public string EntityName { get; set; }
        public string? Description { get; set; }
        public int DisplayOrder { get; set; }
        public bool IsVisible { get; set; } = true;
        public string? SaveConfigJson { get; set; }
        public string? WorkflowJson { get; set; }
        public int? LayoutTemplate { get; set; }
        public bool IsPublic { get; set; } = false;
        public bool IsActive { get; set; } = true;
        public FeaturePageResponse FeaturePage { get; set; }
        public List<PageFieldResponse> Fields { get; set; }
    }
}
