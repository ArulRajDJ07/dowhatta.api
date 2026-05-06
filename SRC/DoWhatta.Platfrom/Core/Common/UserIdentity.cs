using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace DoWhatta.Platform.Core.Common
{
    public class UserIdentity
    {
        public UserIdentity(int id, string? email)
        {
            Id = id;
            Email =email;
        }

        public int Id { get; }
        public string? Email { get; }
    }
   
}
