using DoWhatta.Platform.DTO.Model;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace DoWhatta.Platform.DTO.Features.ProductFeatures.Models
{
    public class AddProductFeatureRequest : BaseModel
    {
        public int ProductId { get; set; }
        public string? FeatureName { get; set; }
        public string? FeatureMenu { get; set; }
        public string? Description { get; set; }
        /// <summary>Stable feature key used by the runtime (e.g. "KNT-ONBOARD"). Null on update keeps the stored value.</summary>
        public string? FeatureCode { get; set; }
        /// <summary>Route of the feature's default page. Null on update keeps the stored value.</summary>
        public string? DefaultRoute { get; set; }
        public string? FeatureType { get; set; }
        public string? DefaultValue { get; set; }
        public int DefaultPageId { get; set; }
        public string? WorkflowJson { get; set; }
        public bool IsCustomizable { get; set; } = false;
        public int FeatureOrder { get; set; } = 0;
        public bool? HasFeatureMenu { get; set; }
        public bool IsActive { get; set; } = true;
    }


}
