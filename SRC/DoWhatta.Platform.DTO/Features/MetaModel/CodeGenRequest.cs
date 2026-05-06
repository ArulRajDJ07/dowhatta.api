using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace DoWhatta.Platform.DTO.Features.MetaModel.Models
{
    public class CodeGenRequest
    {
        public long EntityID { get; set; } 
        public string EntityName { get; set; } = string.Empty;
        public string FeaturePath { get; set; } = string.Empty;
        public string ApplicationPath { get; set; } = string.Empty;
        public string BaseNamespace { get; set; } = "DoWhatta.API";
        public string BasePlatformNamespace { get; set; } = "DoWhatta.Platform";
        public string DTOPath { get; set; } = "DoWhatta.Platform.DTO";
        public string EntityPath { get; set; } = "DoWhatta.Platform.Entities";
    }

    public enum CompileMode { Schema, Entity }

    public enum DatabaseProvider
    {
        SqlServer = 1,
        Sqlite = 2
    }
}
