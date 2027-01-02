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

        /// <summary>
        /// False (default, Konnet): a page that names no role is open to every signed-in user, and to anyone before sign-in
        /// (onboarding screens). True, for a product made in Studio: such a page is closed to everyone, so only pages that
        /// name a role the user holds can be opened, and the public snapshot shows no pages.
        /// </summary>
        public bool ClosePagesWithoutRole { get; set; } = false;
    }
}
