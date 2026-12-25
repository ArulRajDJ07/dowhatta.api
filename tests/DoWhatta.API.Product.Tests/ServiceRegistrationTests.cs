using DoWhatta.API.Product.Apps.Konnet.Features.Home;
using DoWhatta.API.Product.Controllers;
using DoWhatta.Platform.Core.DependencyInjection;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace DoWhatta.API.Product.Tests
{
    /// <summary>
    /// The services scan (AddDependencyInjectionServices) registers a class only when it has an interface named exactly I{ClassName}
    /// that carries the marker. A mismatch registers nothing and the controller fails at run time (500), so check the real scan.
    /// </summary>
    public class ServiceRegistrationTests
    {
        private static readonly System.Reflection.Assembly Api = typeof(KonnetCaller).Assembly;

        private static ServiceCollection Registered()
        {
            var services = new ServiceCollection();
            services.AddDependencyInjectionServices();
            return services;
        }

        [Fact]
        public void Every_marked_class_in_the_API_is_registered_under_its_I_name_interface()
        {
            var unregistered = Api.GetTypes()
                .Where(t => t is { IsClass: true, IsAbstract: false } && typeof(IDependencyInjectionService).IsAssignableFrom(t))
                .Where(t => t.Name != "DatabaseApplicationContextSnapshotStore")   // registered by hand in Program.cs
                .Where(t => t.GetInterface($"I{t.Name}") is null)
                .Select(t => t.FullName)
                .ToList();
            Assert.True(unregistered.Count == 0, "No interface named I<ClassName> (so the scan skips it): " + string.Join(", ", unregistered));
        }

        [Fact]
        public void Controller_constructor_services_that_the_scan_provides_are_registered()
        {
            var services = Registered();
            var registered = services.Select(d => d.ServiceType).ToHashSet();
            // Services the scan is meant to provide: marked interfaces. (Framework and hand-registered types are added in Program.)
            var missing = Api.GetTypes()
                .Where(t => t is { IsClass: true, IsAbstract: false } && typeof(ControllerBase).IsAssignableFrom(t))
                .SelectMany(c => c.GetConstructors().SelectMany(k => k.GetParameters()).Select(p => (Controller: c.Name, p.ParameterType)))
                .Where(x => x.ParameterType.IsInterface && typeof(IDependencyInjectionService).IsAssignableFrom(x.ParameterType))
                .Where(x => !registered.Contains(x.ParameterType))
                .Select(x => $"{x.Controller} needs {x.ParameterType.Name}")
                .Distinct()
                .ToList();
            Assert.True(missing.Count == 0, string.Join("; ", missing));
        }

        [Fact]
        public void The_Admin_partner_and_profile_controllers_get_their_services()
        {
            var registered = Registered().Select(d => d.ServiceType).ToHashSet();
            Assert.Contains(typeof(IAdminPartnerOverviewService), registered);
            Assert.Contains(typeof(DoWhatta.API.Product.Data.Konnet.Repositories.Interfaces.IAdminProfileRepository), registered);
        }
    }
}
