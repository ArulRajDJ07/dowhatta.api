namespace DoWhatta.Platform.Entities
{
    /// <summary>
    /// Lets a <see cref="ProductRole"/> open a feature, or one page of it. With <see cref="FeaturePageId"/> null the
    /// role gets every page of the feature. A page no role is attached to, directly or through its feature, stays
    /// open to every signed-in user.
    /// </summary>
    public class ProductRoleAccess : BaseEntity
    {
        public int ProductRoleId { get; set; }

        public int ProductFeatureId { get; set; }

        /// <summary>Null: the whole feature.</summary>
        public int? FeaturePageId { get; set; }

        /// <summary>Also grants the edit permission (page.{key}.edit), not only view.</summary>
        public bool CanEdit { get; set; }
    }
}
