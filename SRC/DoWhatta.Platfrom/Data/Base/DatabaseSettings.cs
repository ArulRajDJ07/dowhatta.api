using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace DoWhatta.Platform.Data.Base
{
    public class DatabaseSettings 
    {
        public string Provider { get; set; } = "SqlServer";
        public string PlatformDBConnectionString { get; set; } = default!;
        public string ProductDBConnectionString { get; set; } = default!;
        public string ConnectionString { get; set; } = default!; 
        public int CommandTimeoutSeconds { get; set; } = 1200; 
        public int RetryMaxAttempts { get; set; } = 6; 
        public TimeSpan RetryDelayDuration { get; set; } = TimeSpan.FromSeconds(60); 
    }
}
