using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace DoWhatta.Platform.Core.Security
{
    #region Security

    public class ClientCredentials
    {
        public required string ClientId { get; init; }
        public required string Secret { get; init; }
        public string? Audience { get; init; }
        public string? Authority { get; init; }
    }

    #endregion
}
