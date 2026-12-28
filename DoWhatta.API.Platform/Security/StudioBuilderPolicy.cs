using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;

namespace DoWhatta.API.Security
{
    /// <summary>
    /// Studio (the builder) is for the people who build products, not for the people who use them. Every Platform user, including a Konnet
    /// field partner, gets a token from the same login; before this policy any of those tokens could list users, change a user's role, edit
    /// metadata, publish or move a pin. The policy asks for the role key <see cref="RoleKey"/> in the token (a ProductRole of the Studio product), or for the user's id to be listed in <see cref="BuilderUserIdsSetting"/>.
    /// Only sign-in (token acquire, refresh, revoke), onboarding (OTP) and the license check stay open.
    /// </summary>
    public static class StudioBuilderPolicy
    {
        public const string Name = "StudioBuilder";
        public const string RoleKey = "StudioBuilder";
        /// <summary>
        /// Setting with the ids (UserDetail.Id, the NameIdentifier claim of the validated token) of users who count as builders without holding the role.
        /// Empty by default. Use it where the role cannot be given: a login that must keep its app role (a Konnet Admin who also builds), or an
        /// environment that has no Studio product. Being an Admin of an app does not make anyone a builder.
        /// </summary>
        public const string BuilderUserIdsSetting = "Studio:BuilderUserIds";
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
            // The id comes from the validated token's claims, never from the request.
            var userId = (context.User.FindFirst(ClaimTypes.NameIdentifier) ?? context.User.FindFirst("sub"))?.Value;
            if (!string.IsNullOrWhiteSpace(userId)
                && configuration.GetSection(StudioBuilderPolicy.BuilderUserIdsSetting).Get<string[]>() is { Length: > 0 } listed
                && listed.Any(id => string.Equals(id?.Trim(), userId.Trim(), StringComparison.Ordinal)))
            {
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
