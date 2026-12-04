namespace DoWhatta.Platform.Core.Runtime.Settings
{
    public sealed class RuntimeSettings
    {
        public const string SectionName = "Runtime";

        public long DeploymentProductId { get; set; } = 0;
        public string SnapshotProvider { get; set; } = "File";
        public string SnapshotFolder { get; set; } = "Runtime/Snapshots";
        public int SnapshotCacheSeconds { get; set; } = 60;

        public string OrganizationIdClaimType { get; set; } = "org_id";
        public string UserIdClaimType { get; set; } = "sub";
        public string RoleClaimType { get; set; } = "roles";
    }
}
