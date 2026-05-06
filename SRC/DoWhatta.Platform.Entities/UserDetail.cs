using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace DoWhatta.Platform.Entities
{
   
    public class UserDetail : BaseEntity
    {
        public int OrganizationID { get; set; }
        public string UserName { get; set; }
        public int RoleId { get; set; }
        public long PhoneNumber { get; set; }
        public string Password { get; set; }
        public string Verifcation { get; set; }
        public bool IsActive { get; set; }
    }
}
