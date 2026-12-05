namespace DoWhatta.Platform.Entities
{
    /// <summary>
    /// Product entity owned by one organization. OrganizationId is set from the caller's org_id claim
    /// on insert and is a plain id (no foreign key), so product tables can move to their own database.
    /// </summary>
    public interface IOrganizationScoped
    {
        int OrganizationId { get; set; }
    }
}
