using System.Reflection;
using DoWhatta.API.Data.Repositories.Interface;
using DoWhatta.API.Features.Onboarding;
using DoWhatta.API.Features.UserToken;
using DoWhatta.Platform.DTO.Features.User.Models;
using DoWhatta.Platform.Entities;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Xunit;

namespace DoWhatta.API.Platform.Tests
{
    public class GoogleSignInTests
    {
        private class Fake<T> : DispatchProxy where T : class
        {
            public Func<string, object?[]?, object?> Handler { get; set; } = (_, _) => null;
            protected override object? Invoke(MethodInfo? m, object?[]? args)
            {
                var r = Handler(m!.Name, args);
                if (m.ReturnType.IsGenericType && m.ReturnType.GetGenericTypeDefinition() == typeof(Task<>))
                    return typeof(Task).GetMethod(nameof(Task.FromResult))!.MakeGenericMethod(m.ReturnType.GetGenericArguments()[0]).Invoke(null, [r]);
                return r;
            }
            public static T Make(Func<string, object?[]?, object?> h) { var p = Create<T, Fake<T>>(); ((Fake<T>)(object)p).Handler = h; return p; }
        }

        private sealed class Validator(string? email) : IGoogleIdTokenValidator
        {
            public Task<string?> ValidateAsync(string idToken, CancellationToken ct = default) => Task.FromResult(email);
        }

        private static GoogleSignInService Make(string? verifiedEmail, UserDetail? user, bool on = true, Action? issued = null, List<GoogleLink>? links = null)
        {
            var users = Fake<IUserRepository>.Make((n, a) =>
                n == "FindByLogin" && user != null && (string?)a![0] == user.UserName ? user
                : n == "FindByIdAsync" && user != null && Convert.ToInt32(a![0]) == user.Id ? user : null);
            var roles = Fake<IProductRoleRepository>.Make((n, _) => n == "FindByIdAsync" ? new ProductRole { RoleKey = "Admin" } : null);
            var tokens = Fake<IUserTokenIssuer>.Make((_, _) => { issued?.Invoke(); return new TokenResponse { Token = "t", RefreshToken = "r" }; });
            var opts = Options.Create(new GoogleSignInSettings { Enabled = on, ClientId = "abc.apps.googleusercontent.com", Links = links ?? new() });
            return new GoogleSignInService(new Validator(verifiedEmail), users, roles, tokens, opts, NullLogger<GoogleSignInService>.Instance);
        }

        private static readonly GoogleSignInRequest Req = new() { IdToken = "x" };

        [Fact]
        public async Task Existing_active_account_gets_a_token()
        {
            var user = new UserDetail { UserName = "a@b.com", IsActive = true, RoleId = 5 };
            var r = await Make("a@b.com", user).SignIn(Req);
            Assert.Equal("t", r.Token);
            Assert.Equal("Admin", r.RoleKey);
        }

        [Fact]
        public async Task Mobile_user_can_be_linked_to_a_google_email_in_settings()
        {
            var user = new UserDetail { Id = 7, UserName = "9876543210", IsActive = true, RoleId = 5 };
            var links = new List<GoogleLink> { new() { Email = "Admin@B.com", UserId = 7 } };
            Assert.Equal("t", (await Make("admin@b.com", user, links: links).SignIn(Req)).Token);
            await Assert.ThrowsAsync<UnauthorizedAccessException>(() => Make("other@b.com", user, links: links).SignIn(Req));
        }

        [Fact]
        public async Task Unknown_email_is_refused_and_nobody_is_created()
        {
            await Assert.ThrowsAsync<UnauthorizedAccessException>(() => Make("new@b.com", null).SignIn(Req));
        }

        [Fact]
        public async Task Invalid_google_token_is_refused()
        {
            var user = new UserDetail { UserName = "a@b.com", IsActive = true };
            var issued = false;
            await Assert.ThrowsAsync<UnauthorizedAccessException>(() => Make(null, user, issued: () => issued = true).SignIn(Req));
            Assert.False(issued);
        }

        [Fact]
        public async Task Inactive_account_is_refused()
        {
            var user = new UserDetail { UserName = "a@b.com", IsActive = false };
            await Assert.ThrowsAsync<UnauthorizedAccessException>(() => Make("a@b.com", user).SignIn(Req));
        }

        [Fact]
        public async Task Off_means_not_found_and_config_hides_the_client_id()
        {
            var s = Make("a@b.com", new UserDetail { UserName = "a@b.com", IsActive = true }, on: false);
            await Assert.ThrowsAsync<KeyNotFoundException>(() => s.SignIn(Req));
            Assert.Equal(new GoogleConfigResponse(false, null), s.Config());
        }
    }
}
