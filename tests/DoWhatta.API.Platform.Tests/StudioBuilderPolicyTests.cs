using System.Reflection;
using System.Security.Claims;
using DoWhatta.API.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Routing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Xunit;

namespace DoWhatta.API.Platform.Tests
{
    /// <summary>
    /// Studio is for builders. A Konnet partner holds a valid token from the same login, so without a role check it could list users, change a user's
    /// role, edit metadata, publish or move a pin. These tests use the real attributes of every Platform controller.
    /// </summary>
    public class StudioBuilderPolicyTests
    {
        private static readonly Assembly Api = typeof(StudioBuilderPolicy).Assembly;

        /// <summary>The only things a partner (or anyone not signed in) may call on the Platform API: sign-in, onboarding and the license check.</summary>
        private static readonly string[] OpenActions =
        {
            "UserController.AcquireToken", "UserController.RefreshToken", "UserController.RevokeToken",
            "OnboardingController.SendOtp", "OnboardingController.VerifyOtp", "OnboardingController.GoogleConfig", "OnboardingController.GoogleSignIn", "LicenseManagementController.ValidateLicense",
        };

        private static ClaimsPrincipal Person(params string[] roles) =>
            new(new ClaimsIdentity(roles.Select(r => new Claim(ClaimTypes.Role, r)).Append(new Claim(ClaimTypes.NameIdentifier, "7")), "Test"));

        private static ServiceProvider Services(bool anyUser = false, params string[] builderUserIds)
        {
            var settings = new Dictionary<string, string?> { [StudioBuilderPolicy.DisableSetting] = anyUser.ToString() };
            for (var i = 0; i < builderUserIds.Length; i++) settings[$"{StudioBuilderPolicy.BuilderUserIdsSetting}:{i}"] = builderUserIds[i];
            var config = new ConfigurationBuilder().AddInMemoryCollection(settings).Build();
            var services = new ServiceCollection();
            services.AddSingleton<IConfiguration>(config);
            services.AddLogging();
            services.AddAuthorization();
            services.AddStudioBuilderPolicy();
            return services.BuildServiceProvider();
        }

        private static async Task<bool> Allowed(ServiceProvider sp, ClaimsPrincipal user, IEnumerable<IAuthorizeData> data)
        {
            var policy = await AuthorizationPolicy.CombineAsync(sp.GetRequiredService<IAuthorizationPolicyProvider>(), data);
            return (await sp.GetRequiredService<IAuthorizationService>().AuthorizeAsync(user, null, policy!.Requirements)).Succeeded;
        }

        private static IEnumerable<Type> Controllers() => Api.GetTypes().Where(t => t is { IsClass: true, IsAbstract: false } && typeof(ControllerBase).IsAssignableFrom(t));

        private static IEnumerable<MethodInfo> Actions(Type c) =>
            c.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly).Where(m => m.GetCustomAttributes<HttpMethodAttribute>().Any());

        [Fact]
        public async Task The_role_in_the_token_decides()
        {
            using var sp = Services();
            var data = new[] { new AuthorizeAttribute { Policy = StudioBuilderPolicy.Name } };
            Assert.True(await Allowed(sp, Person("12", StudioBuilderPolicy.RoleKey), data));          // the token carries RoleId and the role key
            Assert.True(await Allowed(sp, Person("studiobuilder"), data));                              // case does not matter
            Assert.False(await Allowed(sp, Person("3", "FieldPartner"), data));
            Assert.False(await Allowed(sp, Person("Admin"), data));                                     // a Konnet admin is not a builder
            Assert.False(await Allowed(sp, Person(), data));
            Assert.False(await Allowed(sp, new ClaimsPrincipal(new ClaimsIdentity()), data));          // not signed in
        }

        [Fact]
        public async Task A_listed_user_id_counts_as_a_builder_even_when_the_login_is_a_Konnet_admin_and_nobody_else_does()
        {
            using var sp = Services(builderUserIds: ["1", " 42 "]);
            var data = new[] { new AuthorizeAttribute { Policy = StudioBuilderPolicy.Name } };
            ClaimsPrincipal Admin(string id) => new(new ClaimsIdentity([new Claim(ClaimTypes.Role, "Admin"), new Claim(ClaimTypes.NameIdentifier, id)], "Test"));
            ClaimsPrincipal Partner(string id) => new(new ClaimsIdentity([new Claim(ClaimTypes.Role, "FieldPartner"), new Claim(ClaimTypes.NameIdentifier, id)], "Test"));

            Assert.True(await Allowed(sp, Admin("1"), data));         // listed Admin
            Assert.True(await Allowed(sp, Admin("42"), data));        // spaces around a listed id do not matter
            Assert.False(await Allowed(sp, Admin("2"), data));        // an unlisted Admin
            Assert.False(await Allowed(sp, Admin("11"), data));       // "1" must not match by prefix
            Assert.False(await Allowed(sp, Partner("3"), data));      // a partner
            Assert.True(await Allowed(sp, Partner("1"), data));       // a listed id is a builder whatever other role it holds: that is what listing means
            Assert.False(await Allowed(sp, new ClaimsPrincipal(new ClaimsIdentity()), data));   // not signed in
        }

        [Fact]
        public async Task With_nobody_listed_a_user_id_alone_gets_nobody_in()
        {
            using var sp = Services();
            var data = new[] { new AuthorizeAttribute { Policy = StudioBuilderPolicy.Name } };
            Assert.False(await Allowed(sp, Person("Admin"), data));   // Person() has user id 7
        }

        [Fact]
        public async Task The_emergency_switch_opens_Studio_to_every_signed_in_user_but_not_to_anonymous()
        {
            using var sp = Services(anyUser: true);
            var data = new[] { new AuthorizeAttribute { Policy = StudioBuilderPolicy.Name } };
            Assert.True(await Allowed(sp, Person("FieldPartner"), data));
            Assert.False(await Allowed(sp, new ClaimsPrincipal(new ClaimsIdentity()), data));
        }

        [Fact]
        public async Task Every_Platform_controller_blocks_a_partner_and_lets_a_builder_in_except_the_open_actions()
        {
            using var sp = Services();
            var problems = new List<string>();
            foreach (var c in Controllers())
            {
                var classData = c.GetCustomAttributes<AuthorizeAttribute>(inherit: true).Cast<IAuthorizeData>().ToList();
                foreach (var m in Actions(c))
                {
                    var name = $"{c.Name}.{m.Name}";
                    var anonymous = m.GetCustomAttributes<AllowAnonymousAttribute>().Any() || c.GetCustomAttributes<AllowAnonymousAttribute>().Any();
                    if (anonymous)
                    {
                        if (!OpenActions.Contains(name)) problems.Add($"{name} is open to anonymous callers but is not on the list of open actions.");
                        continue;
                    }
                    if (OpenActions.Contains(name)) problems.Add($"{name} is on the open list but requires sign-in.");
                    var data = classData.Concat(m.GetCustomAttributes<AuthorizeAttribute>()).ToList();
                    if (data.Count == 0) { problems.Add($"{name} has no [Authorize] at all."); continue; }
                    if (await Allowed(sp, Person("3", "FieldPartner"), data)) problems.Add($"{name} lets a field partner in.");
                    if (await Allowed(sp, Person("Admin"), data)) problems.Add($"{name} lets a Konnet admin in.");
                    if (!await Allowed(sp, Person(StudioBuilderPolicy.RoleKey), data)) problems.Add($"{name} keeps a builder out.");
                }
            }
            Assert.True(problems.Count == 0, string.Join(Environment.NewLine, problems));
        }

        [Fact]
        public void The_open_actions_all_exist_so_the_list_cannot_go_stale()
        {
            var existing = Controllers().SelectMany(c => Actions(c).Select(m => $"{c.Name}.{m.Name}")).ToHashSet();
            Assert.All(OpenActions, a => Assert.Contains(a, existing));
        }
    }
}
