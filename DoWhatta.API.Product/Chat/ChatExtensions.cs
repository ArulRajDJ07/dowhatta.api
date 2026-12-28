using Microsoft.Extensions.Options;

namespace DoWhatta.API.Product.Chat
{
    public static class ChatExtensions
    {
        /// <summary>Registers the assistant (called when Chat:Enabled). Provider "Fake" is a scripted model for tests and screenshots only.</summary>
        public static IServiceCollection AddProductChat(this IServiceCollection services, IConfiguration configuration)
        {
            services.Configure<ChatOptions>(configuration.GetSection(ChatOptions.SectionName));
            services.AddSingleton<ChatLimiter>();
            var provider = configuration.GetSection(ChatOptions.SectionName).GetValue<string>(nameof(ChatOptions.Provider));
            if (string.Equals(provider, "Fake", StringComparison.OrdinalIgnoreCase)) services.AddSingleton<IChatModel, FakeChatModel>();
            else services.AddSingleton<IChatModel, AnthropicChatModel>();
            services.AddScoped<ChatService>();
            return services;
        }
    }
}
