namespace DoWhatta.Platform.Entities
{
    /// <summary>
    /// Pins one organization to one published snapshot of a product. The runtime serves the pinned snapshot to
    /// that organization instead of the product's active one, so a publish no longer moves it. Upgrade or roll back
    /// by pointing the pin at another snapshot; remove the pin to follow the active version again.
    /// </summary>
    public class OrganizationSnapshotPin : BaseEntity
    {
        public int OrganizationId { get; set; }

        public int ProductId { get; set; }

        /// <summary>ApplicationContextSnapshot.Id of the pinned version.</summary>
        public int SnapshotId { get; set; }
    }
}
