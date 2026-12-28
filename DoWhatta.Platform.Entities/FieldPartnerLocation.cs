namespace DoWhatta.Platform.Entities
{
    /// <summary>
    /// A field partner's consent to share their position, and the latest position they shared. One row per partner:
    /// the row exists only while consent stands (withdrawing consent deletes it), and each new position replaces the
    /// last, so there is no location history.
    /// </summary>
    public class FieldPartnerLocation : BaseEntity, IOrganizationScoped
    {
        public int OrganizationId { get; set; }
        public int FieldPartnerId { get; set; }
        public DateTime ConsentedAt { get; set; }
        public decimal? Latitude { get; set; }
        public decimal? Longitude { get; set; }
        /// <summary>Radius of uncertainty reported by the device, in metres.</summary>
        public decimal? AccuracyMeters { get; set; }
        public DateTime? RecordedAt { get; set; }
    }
}
