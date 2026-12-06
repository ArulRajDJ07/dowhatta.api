namespace DoWhatta.Platform.Entities
{
    /// <summary>
    /// A role a product defines in Studio, such as "Admin" or "FieldPartner". Published into the snapshot with the
    /// features and pages it may open (<see cref="ProductRoleAccess"/>). <see cref="UserDetail.RoleId"/> points here.
    /// </summary>
    public class ProductRole : BaseEntity, ISoftDeletable
    {
        public int ProductId { get; set; }

        /// <summary>Stable key carried in the token and the snapshot, e.g. "FieldPartner". Unique within the product.</summary>
        public string RoleKey { get; set; } = string.Empty;

        public string Name { get; set; } = string.Empty;

        public string? Description { get; set; }

        public int DisplayOrder { get; set; }

        public bool IsDeleted { get; set; }
    }
}
