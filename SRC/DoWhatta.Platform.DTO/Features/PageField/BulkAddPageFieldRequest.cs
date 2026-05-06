using DoWhatta.Platform.DTO.Features.EntityMasters.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace DoWhatta.Platform.DTO.Features.PageField.Models
{
    public class BulkAddPageFieldRequest
    {
        public ICollection<AddPageFieldRequest> PageFieldList { get; set; }
    }
}
