using DoWhatta.Platform.DTO.Model;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace DoWhatta.Platform.DTO.Features.Organizations.Models
{
    public class AddOrganizationRequest : BaseModel
    {
        public int OrganizationID { get; set; }
        public string Name { get; set; }
        public string LegalName { get; set; }
        public string Domain { get; set; }
        public string About { get; set; }
        public int OrgainizationSubcriptionPlanID { get; set; }
        public string OrgainizationCode { get; set; }
        public int OrgainizationType { get; set; }
        public DateTime TimeZone { get; set; }
        public string MigrationPhase { get; set; }
        public DateTime EffectiveStartDate { get; set; }
        public bool Status { get; set; }
    }
}
