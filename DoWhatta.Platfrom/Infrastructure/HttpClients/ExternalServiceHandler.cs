using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace DoWhatta.Platform.Infrastructure.HttpClients
{
    public class ExternalServiceHandler<TserviceSetings> : DelegatingHandler 
        where TserviceSetings : ExternalServiceSettings
    {
    }
}
