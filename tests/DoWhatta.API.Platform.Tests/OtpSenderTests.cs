using DoWhatta.API.Features.Onboarding;
using System.ComponentModel.DataAnnotations;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Xunit;

namespace DoWhatta.API.Platform.Tests
{
    public class OtpSenderTests
    {
        [Theory]
        [InlineData(9876543210L, "91", "+919876543210")]
        [InlineData(9876543210L, "+91", "+919876543210")]
        [InlineData(919876543210L, "91", "+919876543210")]
        [InlineData(14155550123L, "91", "+14155550123")]
        public void ToE164_adds_country_code_only_to_10_digit_numbers(long phone, string cc, string expected) =>
            Assert.Equal(expected, TwilioOtpSender.ToE164(phone, cc));

        private static IOtpSender Resolve(Dictionary<string, string?> settings)
        {
            var config = new ConfigurationBuilder().AddInMemoryCollection(settings).Build();
            var services = new ServiceCollection();
            services.AddLogging();
            services.Configure<OnboardingSettings>(_ => { });
            OtpSenderRegistration.AddOtpSender(services, config, isDevelopment: true);
            return services.BuildServiceProvider().CreateScope().ServiceProvider.GetRequiredService<IOtpSender>();
        }

        [Fact]
        public void Without_twilio_settings_the_log_only_sender_is_used() =>
            Assert.IsType<LoggingOtpSender>(Resolve(new()));

        [Fact]
        public void A_sid_and_token_without_a_sender_is_not_enough() =>
            Assert.IsType<LoggingOtpSender>(Resolve(new() { ["Twilio:AccountSid"] = "ACx", ["Twilio:AuthToken"] = "t" }));

        [Fact]
        public void Full_twilio_settings_select_the_twilio_sender() =>
            Assert.IsType<TwilioOtpSender>(Resolve(new()
            {
                ["Twilio:AccountSid"] = "ACx", ["Twilio:AuthToken"] = "t", ["Twilio:MessagingServiceSid"] = "MGx"
            }));

        [Theory]
        [InlineData(919876543210L, 9876543210L)]   // 91XXXXXXXXXX and +91XXXXXXXXXX
        [InlineData(9876543210L, 9876543210L)]     // 09876543210 parses to this too
        [InlineData(14155550123L, 14155550123L)]   // other countries are left alone
        [InlineData(449876543210L, 449876543210L)]
        public void Indian_numbers_reduce_to_one_ten_digit_form(long input, long expected) =>
            Assert.Equal(expected, OnboardingService.Normalize(input, "91"));

        [Fact]
        public void All_forms_of_a_number_share_one_code_and_one_rate_limit()
        {
            // The send and check keys use the normalized number, so both forms hit the same code and the same limit.
            Assert.Equal(OnboardingService.Normalize(919876543210, "91"), OnboardingService.Normalize(9876543210, "91"));
        }

        private static readonly string[] India = { "91" };

        [Theory]
        [InlineData(9876543210L)]
        [InlineData(919876543210L)]
        public void India_mobiles_are_allowed(long phone) =>
            OnboardingService.CheckCountry(phone, India, "91");

        [Theory]
        [InlineData(14155550123L)]    // US, 11 digits
        [InlineData(447911123456L)]   // UK
        [InlineData(5876543210L)]     // 10 digits but not an Indian mobile (starts 5)
        [InlineData(91987654321L)]    // +91 with a 9-digit number
        public void Other_numbers_are_refused(long phone) =>
            Assert.Throws<ValidationException>(() => OnboardingService.CheckCountry(phone, India, "91"));

        private static OtpStore Store(OnboardingSettings s) =>
            new(new MemoryDistributedCache(Options.Create(new MemoryDistributedCacheOptions())), Options.Create(s), TimeProvider.System);

        [Fact]
        public async Task One_ip_address_is_limited_across_different_numbers()
        {
            var store = Store(new() { MaxSendsPerIpPerHour = 2, ResendAfterSeconds = 0 });
            await store.Issue(9876543210, "1.2.3.4");
            await store.Issue(9876543211, "1.2.3.4");
            await Assert.ThrowsAsync<OtpRateLimitException>(() => store.Issue(9876543212, "1.2.3.4"));
            await store.Issue(9876543212, "5.6.7.8"); // another address is unaffected
        }

        [Fact]
        public async Task The_daily_cap_stops_sending_for_everyone()
        {
            var store = Store(new() { DailySendCap = 2, ResendAfterSeconds = 0, MaxSendsPerIpPerHour = 0 });
            await store.Issue(9876543210);
            await store.Issue(9876543211);
            await Assert.ThrowsAsync<OtpRateLimitException>(() => store.Issue(9876543212));
        }

        [Fact]
        public async Task A_number_is_still_limited_per_hour()
        {
            var store = Store(new() { MaxSendsPerHour = 1, ResendAfterSeconds = 0 });
            await store.Issue(9876543210, "1.1.1.1");
            await Assert.ThrowsAsync<OtpRateLimitException>(() => store.Issue(9876543210, "2.2.2.2"));
        }
    }
}
