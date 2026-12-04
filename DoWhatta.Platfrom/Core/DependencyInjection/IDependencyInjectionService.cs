using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace DoWhatta.Platform.Core.DependencyInjection
{
    public interface IDependencyInjectionService
    {
    }

    public interface IscopedService : IDependencyInjectionService
    {
    }

    public interface IsingletonService : IDependencyInjectionService
    {
    }
}
