namespace DoWhatta.Platform.Entities
{
    /// <summary>
    /// Entity removed by soft delete: a delete sets <see cref="IsDeleted"/> instead of removing the row,
    /// and every query of the DbContext hides deleted rows. Undo by setting IsDeleted back to 0 in SQL.
    /// </summary>
    public interface ISoftDeletable
    {
        bool IsDeleted { get; set; }
    }
}
