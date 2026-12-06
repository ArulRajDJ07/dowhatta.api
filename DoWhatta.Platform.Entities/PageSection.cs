using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace DoWhatta.Platform.Entities
{
    public class PageSection : BaseEntity, ISoftDeletable
    {
        public bool IsDeleted { get; set; }

        public int FeaturePageId { get; set; }
        public string PageTitle { get; set; }
        public string EntityName { get; set; }
        public string? Description { get; set; }
        public int DisplayOrder { get; set; }
        public bool IsVisible { get; set; } = true;
        public int? LayoutTemplate { get; set; }
        public string? SaveConfigJson { get; set; }
        public string? WorkflowJson { get; set; }
        public bool IsPublic { get; set; } = false;
        public bool IsActive { get; set; } = true;

        public FeaturePage Page { get; set; }
        public ICollection<PageField> Fields { get; set; }
    }
}
    