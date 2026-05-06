using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace DoWhatta.Platform.Entities
{
    public class EntityPropertyMetaModel : BaseEntity
    {
        public int ProductId { get; set; } = default!;
        public int EntityMetaModelId { get; set; }
        public string PropertyName { get; set; } = default!;
        public string PropertyType { get; set; } = default!;
        public bool IsRequired { get; set; }
        public int? MaxLength { get; set; }
        public string? ForeignKeyEntity { get; set; } // optional
        public string? NavigationProperty { get; set; }
        public EntityMetaModel Entity { get; set; } = default!;
    }
}
