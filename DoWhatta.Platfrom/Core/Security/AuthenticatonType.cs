using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace DoWhatta.Platform.Core.Security
{
    public enum AuthenticationType
    {
        ApiServiceKey,
        JwtBearerAzureAD,
        JwtBearer,
        ApiEventServiceKey
    }
}
