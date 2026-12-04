using DoWhatta.Platform.DTO.Model;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace DoWhatta.Platform.DTO.Features.MetaModel.Models
{
    public class EntityMetaModelResponse :BaseModel
    {
        public int ProductId { get; set; } = default!;
        public int FeatureId { get; set; } = default!;
        public int PageID { get; set; } = default!;
        public int SectionId { get; set; } = default!;
        public string EntityName { get; set; } = default!;
        public string TableName { get; set; } = default!;
        public string Description { get; set; } = default!;
        public string DatabaseMarker { get; set; } = default!;
        public string PrimaryKey { get; set; } = "Id";
        public List<EntityPropertyMetaModelResponse> Properties { get; set; } = new();
    }
}
