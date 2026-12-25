using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;

namespace DoWhatta.API.Security
{
    /// <summary>
    /// Studio (the builder) is for the people who build products, not for the people who use them. Every Platform user, including a Konnet
    /// field partner, gets a token from the same login; before this policy any of those tokens could list users, change a user's role, edit
    /// metadata, publish or move a pin. The policy asks for the role key <see cref="RoleKey"/> in the token (a ProductRole of the Studio product).
    /// Only sign-in (token acquire, refresh, revoke), onboarding (OTP) and the license check stay open.
    /// </summary>
    public static class StudioBuilderPolicy
    {
        public const string Name = "StudioBuilder";
        public const string RoleKey = "StudioBuilder";
        /// <summary>Setting that switches the check off (true = anyone signed in, as before). For an emergency only; the default is on.</summary>
        public const string DisableSetting = "Studio:AllowAnySignedInUser";

        public static IServiceCollection AddStudioBuilderPolicy(this IServiceCollection services)
        {
            services.AddSingleton<IAuthorizationHandler, StudioBuilderHandler>();
            services.AddAuthorizationBuilder().AddPolicy(Name, p => p.RequireAuthenticatedUser().AddRequirements(new StudioBuilderRequirement()));
            return services;
        }
    }

    public sealed class StudioBuilderRequirement : IAuthorizationRequirement { }

    public sealed class StudioBuilderHandler(IConfiguration configuration, ILogger<StudioBuilderHandler> logger) : AuthorizationHandler<StudioBuilderRequirement>
    {
        protected override Task HandleRequirementAsync(AuthorizationHandlerContext context, StudioBuilderRequirement requirement)
        {
            if (context.User.Identity?.IsAuthenticated != true) return Task.CompletedTask;
            if (configuration.GetValue<bool>(StudioBuilderPolicy.DisableSetting))
            {
                logger.LogWarning("{Setting} is on: Studio is open to every signed-in user.", StudioBuilderPolicy.DisableSetting);
                context.Succeed(requirement);
                return Task.CompletedTask;
            }
            var held = context.User.FindAll(ClaimTypes.Role).Concat(context.User.FindAll("role")).Concat(context.User.FindAll("roles"));
            if (held.Any(c => string.Equals(c.Value, StudioBuilderPolicy.RoleKey, StringComparison.OrdinalIgnoreCase)))
                context.Succeed(requirement);
            return Task.CompletedTask;
        }
    }
}
