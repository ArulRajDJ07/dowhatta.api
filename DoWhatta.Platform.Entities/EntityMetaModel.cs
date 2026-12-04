using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace DoWhatta.Platform.Entities
{
    public class EntityMetaModel : BaseEntity
    {
        public int ProductId { get; set; } = default!;
        public int FeatureId { get; set; } = default!;
        public int PageID { get; set; } = default!;
        public int SectionId { get; set; } = default!;
        public string EntityName { get; set; } = default!;
        public string TableName { get; set; } = default!;
        public string DatabaseMarker { get; set; } = default!;
        public string Description { get; set; } = default!;
        public string PrimaryKey { get; set; } = "Id";
        public ICollection<EntityPropertyMetaModel> Properties { get; set; } 
    }
}
