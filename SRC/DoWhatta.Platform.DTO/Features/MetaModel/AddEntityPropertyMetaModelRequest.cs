using DoWhatta.Platform.DTO.Features.MetaModel.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace DoWhatta.Platform.DTO.Features.MetaModel
{
   public class AddEntityPropertyMetaModelRequest
    {
        public int EntityMetaModelId { get; set; }
        public string PropertyName { get; set; } = default!;
        public string PropertyType { get; set; } = default!;
        public bool IsRequired { get; set; }
    }

    public class BulkAddEntityPropertyMetaModelRequest
    {
        public ICollection<AddEntityPropertyMetaModelRequest> Properties { get; set; }
    }
}
