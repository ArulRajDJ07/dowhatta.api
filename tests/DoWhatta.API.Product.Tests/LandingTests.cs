using DoWhatta.Platform.Core.Runtime.Services;
using DoWhatta.Platform.DTO.Runtime.Models;
using Xunit;

namespace DoWhatta.API.Product.Tests
{
    public class LandingTests
    {
        private static ApplicationContextSnapshotDto Snapshot() => new()
        {
            LandingRoute = "onboarding/role",
            Roles = { new RoleDto { RoleKey = "Admin" }, new RoleDto { RoleKey = "FieldPartner" } }
        };

        private static List<NavigationItemDto> Menus(params string[] routes) =>
            routes.Select(r => new NavigationItemDto { Route = r }).ToList();

        [Fact]
        public void User_with_a_role_gets_their_first_menu_not_the_onboarding_entry_page()
        {
            Assert.Equal("tasks", RuntimeContextService.RoleFallbackLanding(Snapshot(), Menus("tasks", "apartments"), ["FieldPartner"]));
        }

        [Fact]
        public void Product_landing_route_is_kept_when_a_menu_leads_there()
        {
            Assert.Equal("onboarding/role", RuntimeContextService.RoleFallbackLanding(Snapshot(), Menus("tasks", "onboarding/role"), ["Admin"]));
        }

        [Fact]
        public void User_without_a_role_or_without_menus_keeps_the_usual_landing()
        {
            Assert.Null(RuntimeContextService.RoleFallbackLanding(Snapshot(), Menus("tasks"), []));
            Assert.Null(RuntimeContextService.RoleFallbackLanding(Snapshot(), Menus("tasks"), ["Unknown"]));
            Assert.Null(RuntimeContextService.RoleFallbackLanding(Snapshot(), Menus(), ["Admin"]));
        }
    }
}
