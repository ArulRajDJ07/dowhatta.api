using DoWhatta.API.Features.Onboarding;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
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
    }
}
