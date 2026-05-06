using DoWhatta.Platform.DTO.Features.FeaturePage;
using DoWhatta.Platform.DTO.Features.FeaturePage.Models;
using DoWhatta.Platform.DTO.Model;
using DoWhatta.Platform.Entities;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace DoWhatta.Platform.DTO.Features.PageField.Models
{
    public class PageFieldResponse : BaseModel
    {
        public int PageFieldId { get; set; }
        public int PageSectionId { get; set; }
        public string FieldName { get; set; } // Label for the field
        public PageFieldType FieldType { get; set; } // e.g. text, radio, dropdown, date
        public string? Placeholder { get; set; }
        public string EntityFieldName { get; set; }
        public string? Tooltip { get; set; }
        public string? Value { get; set; }
        public int? DisplayOrder { get; set; } = 0;
        public bool IsRequired { get; set; } = false;
        public bool IsVisible { get; set; } = true;
        public bool IsReadOnly { get; set; } = false;
        public int? Row { get; set; }
        public int? Width { get; set; }
        public string? CssClass { get; set; } // for styling (e.g., Bootstrap)
        public string? Style { get; set; } // inline style
        public string? OptionsJson { get; set; }
        public string? ValidationRulesJson { get; set; }
        public string? RenderConditionExpression { get; set; }
        public bool IsActive { get; set; }
        public FeaturePageResponse Page { get; set; }
    }

}
