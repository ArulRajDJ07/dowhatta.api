using AutoMapper.Execution;
using Microsoft.Extensions.DependencyInjection;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Threading.Tasks;



namespace DoWhatta.Platform.Core.DependencyInjection
{
    public static class DependencyInjectionExtensions
    {
        public static IServiceCollection AddDependencyInjectionServices(this IServiceCollection services)
        {
            var diService = typeof(IDependencyInjectionService);

            var callingAssembly = Assembly.GetCallingAssembly();

            var compatibleAssemblies = GetCompatibleAssemblies(callingAssembly);

            var types = AppDomain.CurrentDomain.GetAssemblies()
                .SelectMany(s => s.GetTypes())
                .Where(p => diService.IsAssignableFrom(p) && !p.IsInterface).Select(s => new
                {
                    Service = s.GetInterface($"I{s.Name}"),
                    Implementation = s
                }).Where(x => x.Service != null);


            foreach (var type in types)
            {
                var lifetime = GetServiceLifetime(type.Service!);
                var descriptor = new ServiceDescriptor(type.Service!, type.Implementation, lifetime);
                services.Add(descriptor);
            }

            return services;
        }

        private static ServiceLifetime GetServiceLifetime(Type serviceType)
        {
            if (typeof(IscopedService).IsAssignableFrom(serviceType))
                return ServiceLifetime.Scoped;
            if (typeof(IsingletonService).IsAssignableFrom(serviceType))
                return ServiceLifetime.Singleton;
            return ServiceLifetime.Transient;
        }

        private static IEnumerable<Assembly> GetCompatibleAssemblies(params Assembly[] assemblies)
        {
            var currentAssembly = Assembly.GetAssembly(typeof(IDependencyInjectionService));
            return assemblies.Where(a => a.FullName != currentAssembly?.FullName);
        }
    }
}
