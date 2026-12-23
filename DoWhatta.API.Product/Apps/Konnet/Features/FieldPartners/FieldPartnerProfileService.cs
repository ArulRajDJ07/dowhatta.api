using System.ComponentModel.DataAnnotations;
using System.Reflection;
using System.Text.Json;
using AutoMapper;
using DoWhatta.API.Product.Data.Konnet.Repositories.Interfaces;
using DoWhatta.Platform.Core.DependencyInjection;
using DoWhatta.Platform.DTO.Features.FieldPartners.Models;
using DoWhatta.Platform.Entities;

namespace DoWhatta.API.Product.Apps.Konnet.Features.FieldPartners
{
    /// <summary>A field partner with the required fields still empty, so onboarding can show what is left.</summary>
    public sealed record FieldPartnerProfileResponse(FieldPartnerResponse Partner, List<string> MissingFields, bool IsComplete);

    public interface IFieldPartnerProfileService
    {
        /// <summary>Changes only the fields present in <paramref name="changes"/>.</summary>
        Task<FieldPartnerProfileResponse> Patch(int id, JsonElement changes, CancellationToken ct = default);

        /// <summary>The signed-in partner's own record, found by mobile number. Null when not started yet.</summary>
        Task<FieldPartnerProfileResponse?> GetMine(string mobileNumber, CancellationToken ct = default);

        /// <summary>Creates the signed-in partner's record on first save, then changes only the fields present.</summary>
        Task<FieldPartnerProfileResponse> PatchMine(string mobileNumber, JsonElement changes, CancellationToken ct = default);

        /// <summary>Sets Pending, Approved or Rejected. Callers must already have checked that the caller is an Admin.</summary>
        Task<FieldPartnerResponse> SetApprovalStatus(int id, string status, CancellationToken ct = default);

        /// <summary>Partners waiting for approval, oldest first, for the Admin's Approve Partners list.</summary>
        Task<List<PendingPartnerItem>> ListPending(CancellationToken ct = default);
    }

    /// <summary>One row of the Approve Partners list. <c>Name</c> falls back to the mobile number when the partner has not entered a name.</summary>
    public sealed record PendingPartnerItem(int Id, string Name, string? City, string? MobileNumber, string ApprovalStatus);

    /// <summary>
    /// Partial updates for field partners, for onboarding that saves the profile and the documents on separate
    /// screens. Required columns are NOT NULL, so a record started from the profile screen keeps empty strings
    /// (and no date of birth) until later screens fill them; <see cref="FieldPartnerProfileResponse.MissingFields"/>
    /// lists what is still empty. Unknown fields, fields that can't be set, values of the wrong type, and a required
    /// field set to null or empty are rejected with <see cref="ValidationException"/> (400).
    /// </summary>
    public sealed class FieldPartnerProfileService(IFieldPartnerRepository repository, IMapper mapper) : IFieldPartnerProfileService, IscopedService
    {
        private static readonly HashSet<string> NotPatchable = new(StringComparer.OrdinalIgnoreCase)
        {
            nameof(FieldPartner.Id), nameof(FieldPartner.OrganizationId), nameof(FieldPartner.IsDeleted),
            nameof(FieldPartner.CreatedAt), nameof(FieldPartner.ModifiedAt), nameof(FieldPartner.ModifiedBy),
            nameof(FieldPartner.ApprovalStatus)   // only the Admin approve / reject endpoints change it
        };

        private static readonly Dictionary<string, PropertyInfo> Patchable = typeof(FieldPartner)
            .GetProperties(BindingFlags.Public | BindingFlags.Instance)
            .Where(p => p.CanWrite && !NotPatchable.Contains(p.Name))
            .ToDictionary(p => p.Name, StringComparer.OrdinalIgnoreCase);

        private static readonly JsonSerializerOptions Json = new() { PropertyNameCaseInsensitive = true };

        public async Task<FieldPartnerProfileResponse> Patch(int id, JsonElement changes, CancellationToken ct = default)
        {
            var partner = await repository.FindByIdAsync(id, ct) ?? throw new KeyNotFoundException($"Field partner {id} not found.");
            Apply(partner, changes, lockMobile: false);
            return ToResponse(await repository.UpdateAsync(partner, ct));
        }

        public async Task<FieldPartnerResponse> SetApprovalStatus(int id, string status, CancellationToken ct = default)
        {
            var partner = await repository.FindByIdAsync(id, ct) ?? throw new KeyNotFoundException($"Field partner {id} not found.");
            partner.ApprovalStatus = status;
            return mapper.Map<FieldPartnerResponse>(await repository.UpdateAsync(partner, ct));
        }

        public async Task<List<PendingPartnerItem>> ListPending(CancellationToken ct = default) =>
            (await repository.FindAllAsync(p => !p.IsDeleted && p.ApprovalStatus == ApprovalStatuses.Pending, ct))
                .OrderBy(p => p.Id)
                .Select(p => new PendingPartnerItem(
                    p.Id,
                    !string.IsNullOrWhiteSpace(p.FullName) ? p.FullName : (!string.IsNullOrWhiteSpace(p.MobileNumber) ? p.MobileNumber : $"Partner {p.Id}"),
                    p.City, p.MobileNumber, p.ApprovalStatus))
                .ToList();

        public async Task<FieldPartnerProfileResponse?> GetMine(string mobileNumber, CancellationToken ct = default)
        {
            var partner = await FindMine(mobileNumber, ct);
            return partner is null ? null : ToResponse(partner);
        }

        public async Task<FieldPartnerProfileResponse> PatchMine(string mobileNumber, JsonElement changes, CancellationToken ct = default)
        {
            var partner = await FindMine(mobileNumber, ct);
            if (partner is null)
            {
                partner = NewDraft(mobileNumber);
                Apply(partner, changes, lockMobile: true);
                return ToResponse(await repository.AddAsync(partner, ct));
            }
            Apply(partner, changes, lockMobile: true);
            return ToResponse(await repository.UpdateAsync(partner, ct));
        }

        #region Helpers

        private async Task<FieldPartner?> FindMine(string mobileNumber, CancellationToken ct)
        {
            var id = (await repository.FindAllAsync(p => p.MobileNumber == mobileNumber, ct)).OrderBy(p => p.Id).Select(p => (int?)p.Id).FirstOrDefault();
            return id is null ? null : await repository.FindByIdAsync(id.Value, ct);
        }

        // Required strings start empty (the columns are NOT NULL); optional ones stay null.
        private static FieldPartner NewDraft(string mobileNumber)
        {
            var partner = new FieldPartner();
            foreach (var p in Patchable.Values.Where(p => p.PropertyType == typeof(string) && IsRequired(p)))
                p.SetValue(partner, string.Empty);
            partner.MobileNumber = mobileNumber;
            return partner;
        }

        private static void Apply(FieldPartner partner, JsonElement changes, bool lockMobile)
        {
            if (changes.ValueKind != JsonValueKind.Object)
                throw new ValidationException("The body must be a JSON object of the fields to change.");

            var errors = new List<string>();
            foreach (var field in changes.EnumerateObject())
            {
                if (!Patchable.TryGetValue(field.Name, out var prop))
                {
                    errors.Add(NotPatchable.Contains(field.Name) ? $"'{field.Name}' can't be changed." : $"'{field.Name}' is not a field partner field.");
                    continue;
                }
                if (lockMobile && prop.Name == nameof(FieldPartner.MobileNumber))
                {
                    errors.Add("MobileNumber comes from your sign-in and can't be changed here.");
                    continue;
                }

                // The partner's own save ignores nulls: a field the screen hides (e.g. driving license for a partner
                // without a bike) arrives as null and must neither fail nor clear what is stored.
                if (lockMobile && field.Value.ValueKind == JsonValueKind.Null) continue;

                object? value;
                try { value = field.Value.Deserialize(prop.PropertyType, Json); }
                catch (JsonException) { errors.Add($"'{prop.Name}' has the wrong type."); continue; }

                if (IsRequired(prop) && (value is null || value is string s && string.IsNullOrWhiteSpace(s)))
                {
                    errors.Add($"'{prop.Name}' is required and can't be emptied.");
                    continue;
                }
                prop.SetValue(partner, value);
            }

            if (errors.Count > 0) throw new ValidationException(string.Join(" ", errors));
        }

        private static bool IsRequired(PropertyInfo p) => p.GetCustomAttribute<RequiredAttribute>() is not null;

        private static List<string> Missing(FieldPartner partner) =>
            Patchable.Values
                .Where(IsRequired)
                .Where(p => p.GetValue(partner) switch
                {
                    null => true,
                    string s => string.IsNullOrWhiteSpace(s),
                    DateTime d => d == default,
                    _ => false
                })
                .Select(p => p.Name)
                .OrderBy(n => n)
                .ToList();

        private FieldPartnerProfileResponse ToResponse(FieldPartner partner)
        {
            var missing = Missing(partner);
            return new FieldPartnerProfileResponse(mapper.Map<FieldPartnerResponse>(partner), missing, missing.Count == 0);
        }

        #endregion
    }
}
