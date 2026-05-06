using Microsoft.Extensions.Primitives;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace DoWhatta.Platform.Core.Common
{
    public interface IUserContextProvider
    {
        public Dictionary<string, StringValues> Headers { get; }
        public UserIdentity GetUserIdentity();
        public long? OrganizationId { get; }
        public string? CorrelationId { get; }

    }
}
