using DoWhatta.Platform.DTO.Model;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace DoWhatta.Platform.DTO.Features.User.Models
{

    public class UserResponse : BaseModel
    {
        public int OrganizationID { get; set; }
        public string UserName { get; set; }
        public int RoleId { get; set; }
        public long PhoneNumber { get; set; }
        public string Password { get; set; }
        public string Verifcation { get; set; }
        public bool IsActive { get; set; }
        public DateTimeOffset? ModifiedDate { get; set; }
    }
}
