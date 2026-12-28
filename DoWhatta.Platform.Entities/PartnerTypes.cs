namespace DoWhatta.Platform.Entities
{
    /// <summary>
    /// What a Field Partner may do without waiting for an Admin. Standard (everyone starts here): apartments they add wait
    /// for Admin approval before they can be listed. Trusted: apartments they add are approved at once. Only an Admin sets it.
    /// </summary>
    public static class PartnerTypes
    {
        public const string Standard = "Standard";
        public const string Trusted = "Trusted";

        public static bool IsValid(string? value) =>
            string.Equals(value, Standard, StringComparison.OrdinalIgnoreCase) || string.Equals(value, Trusted, StringComparison.OrdinalIgnoreCase);

        /// <summary>The stored spelling of a valid type, or null.</summary>
        public static string? Normalize(string? value) =>
            string.Equals(value?.Trim(), Standard, StringComparison.OrdinalIgnoreCase) ? Standard
            : string.Equals(value?.Trim(), Trusted, StringComparison.OrdinalIgnoreCase) ? Trusted : null;
    }
}
