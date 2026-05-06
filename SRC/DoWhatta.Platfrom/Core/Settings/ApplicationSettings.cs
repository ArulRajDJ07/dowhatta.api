using DoWhatta.Platform.Core.Security;

namespace DoWhatta.Platform.Core.Settings
{
    #region Application Settings

    public  class ApplicationSettings
    {
        public AuthenticationType AuthenticationMode { get; set; }
        public bool EnableRequestLogging { get; set; }
        public required ApplicationConfiguration Configuration { get; init; }
        public required LoggingOptions Logging { get; init; }
    }

    #endregion

   

    #region Configuration

    public  class ApplicationConfiguration
    {
        public required string ConnectionString { get; init; }
        public TimeSpan RefreshInterval { get; init; } = TimeSpan.FromMinutes(30);
    }

    #endregion

    #region Logging 

    public sealed class LoggingOptions
    {
        public bool IsEnabled { get; set; } = true;
        public string MinimumLogLevel { get; set; } = "Information";
        public bool UseStructuredLogging { get; set; } = true;
    }

    public static class AppConfigurationConstant
    {
        public const string SentinelKey = "DoWhatta.Refreshkey";
    }

    #endregion
}
