using DoWhatta.Platform.Core.Authentication.JWT;
using DoWhatta.Platform.Core.Settings;
using DoWhatta.Platform.Infrastructure.Messaging.ServiceBus;

namespace DoWhatta.API
{
    public class AppSettings : ApplicationSettings
    {

        public JwtSettings JwtBearerSettings { get; set; } = default;
        public ServiceBusSettings ServiceBusSettings { get; set; } = default;
    }
}
