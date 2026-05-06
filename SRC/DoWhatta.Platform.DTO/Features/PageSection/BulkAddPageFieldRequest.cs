using DoWhatta.Platform.DTO.Features.EntityMasters.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace DoWhatta.Platform.DTO.Features.PageSections.Models
{
    public class BulkPageSectionRequest
    {
        public ICollection<AddPageSectionRequest> PageSectionList { get; set; }
    }
}
