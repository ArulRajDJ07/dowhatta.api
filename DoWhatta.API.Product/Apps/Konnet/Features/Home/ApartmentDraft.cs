namespace DoWhatta.API.Product.Apps.Konnet.Features.Home
{
    /// <summary>The starting values of the Add Apartment form (GET api/product/apartments/new).</summary>
    /// <param name="ContactNumber">The caller's own number, only when they have no field partner profile (their apartment can then only be saved with it); else null.</param>
    /// <param name="ProfileNotice">For a Field Partner with no profile yet: what to tell them before the form starts. Null otherwise, so the form shows nothing.</param>
    public sealed record ApartmentDraft(string? ContactNumber, string? ProfileNotice)
    {
        public const string MissingProfileNotice =
            "Your field partner profile isn't finished, so a new apartment is saved with your own mobile number as its contact number (already filled in). Finish your profile to add apartments as a field partner.";

        public static ApartmentDraft For(KonnetCaller caller, bool hasProfile)
        {
            if (caller.IsAdmin || caller.Mobile is null || hasProfile) return new ApartmentDraft(null, null);
            return new ApartmentDraft(caller.Mobile, caller.Is(KonnetCaller.FieldPartner) ? MissingProfileNotice : null);
        }
    }
}
