using System.ComponentModel.DataAnnotations;
using System.Reflection;
using System.Text.Json;
using AutoMapper;
using DoWhatta.API.Product.Apps.Konnet.Features.Home;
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

        /// <summary>Sets Standard or Trusted (400 for anything else). Callers must already have checked that the caller is an Admin.</summary>
        Task<FieldPartnerResponse> SetPartnerType(int id, string? partnerType, CancellationToken ct = default);

        /// <summary>Partners waiting for approval, oldest first, for the Admin's Approve Partners list.</summary>
        Task<List<PendingPartnerItem>> ListPending(CancellationToken ct = default);

        /// <summary>
        /// An Admin adds a partner (already Approved). Only name, mobile number and city are needed; the partner gives the rest
        /// (and their documents) after signing in with the same number. Callers must already have checked that the caller is an Admin.
        /// </summary>
        Task<FieldPartnerProfileResponse> AddByAdmin(AdminAddPartnerRequest request, CancellationToken ct = default);

        /// <summary>Every partner, newest first, as the Admin's Field Partners list shows them (no documents, no bank details).</summary>
        Task<List<AdminPartnerItem>> ListForAdmin(CancellationToken ct = default);
    }

    /// <summary>What an Admin types to add a field partner. Text only: dates, documents and bank details come from the partner.</summary>
    public sealed class AdminAddPartnerRequest
    {
        public string? FullName { get; set; }
        /// <summary>Digits, with or without a country code and spaces, e.g. "98765 43210" or "+91 98765 43210".</summary>
        public string? MobileNumber { get; set; }
        public string? City { get; set; }
        public string? EmailAddress { get; set; }
        public string? Pincode { get; set; }
        public string? CurrentAddress { get; set; }
        public string? VehicleType { get; set; }
        /// <summary>File id (api/product/files) of the partner's profile picture, uploaded by the Admin.</summary>
        public string? ProfilePhoto { get; set; }
    }

    /// <summary>One row of the Admin's Field Partners list. ProfilePhoto is a file id, shown as a picture on the row.</summary>
    public sealed record AdminPartnerItem(int Id, string FullName, string? MobileNumber, string? City, string? VehicleType, string ApprovalStatus, string? ProfilePhoto, string PartnerType = PartnerTypes.Standard);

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
            nameof(FieldPartner.ApprovalStatus),  // only the Admin approve / reject endpoints change it
            nameof(FieldPartner.PartnerType)      // only the Admin partner-type endpoint changes it
        };

        private static readonly Dictionary<string, PropertyInfo> Patchable = typeof(FieldPartner)
            .GetProperties(BindingFlags.Public | BindingFlags.Instance)
            .Where(p => p.CanWrite && !NotPatchable.Contains(p.Name))
            .ToDictionary(p => p.Name, StringComparer.OrdinalIgnoreCase);

        private static readonly JsonSerializerOptions Json = new() { PropertyNameCaseInsensitive = true };

        /// <summary>Vehicles whose rider must show a driving license (the sign-up vehicle cards say "Driving license required" for these only).</summary>
        private static readonly string[] VehiclesNeedingLicense = ["Bike"];

        /// <summary>The document fields of the sign-up Documents step.</summary>
        private static readonly string[] DocumentFields = [nameof(FieldPartner.PanCard), nameof(FieldPartner.ProfilePhoto), nameof(FieldPartner.DrivingLicense)];

        /// <summary>True when this vehicle needs a driving license. An empty or other vehicle does not.</summary>
        public static bool NeedsDrivingLicense(string? vehicleType) =>
            VehiclesNeedingLicense.Contains((vehicleType ?? "").Trim(), StringComparer.OrdinalIgnoreCase);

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

        public async Task<FieldPartnerResponse> SetPartnerType(int id, string? partnerType, CancellationToken ct = default)
        {
            var type = PartnerTypes.Normalize(partnerType)
                ?? throw new ValidationException($"Partner type must be {PartnerTypes.Standard} or {PartnerTypes.Trusted}.");
            var partner = await repository.FindByIdAsync(id, ct) ?? throw new KeyNotFoundException($"Field partner {id} not found.");
            partner.PartnerType = type;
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

        public async Task<FieldPartnerProfileResponse> AddByAdmin(AdminAddPartnerRequest request, CancellationToken ct = default)
        {
            var errors = new List<string>();
            var name = Clean(request.FullName);
            var city = Clean(request.City);
            if (name is null) errors.Add("Full name is required.");
            if (city is null) errors.Add("City is required.");

            // Stored as digits only, the way sign-in stores the number from the token, so the partner's own sign-in finds this row.
            var mobile = new string((request.MobileNumber ?? "").Where(char.IsDigit).ToArray());
            var key = KonnetCaller.PhoneKey(mobile);
            if (mobile.Length > 15 || key is null) errors.Add("Mobile number must be 7 to 15 digits.");
            else if ((await repository.FindAllAsync(p => !p.IsDeleted, ct)).Any(p => KonnetCaller.PhoneKey(p.MobileNumber) == key))
                errors.Add("A field partner with this mobile number already exists.");

            var email = Clean(request.EmailAddress);
            if (email is not null && !new EmailAddressAttribute().IsValid(email)) errors.Add("Email is not valid.");
            if (errors.Count > 0) throw new ValidationException(string.Join(" ", errors));

            var partner = NewDraft(mobile);
            partner.FullName = name!;
            partner.City = city!;
            partner.EmailAddress = email;
            partner.Pincode = Clean(request.Pincode) ?? string.Empty;
            partner.CurrentAddress = Clean(request.CurrentAddress) ?? string.Empty;
            partner.VehicleType = Clean(request.VehicleType) ?? string.Empty;
            partner.ProfilePhoto = Clean(request.ProfilePhoto) ?? string.Empty;
            partner.ApprovalStatus = ApprovalStatuses.Approved;
            return ToResponse(await repository.AddAsync(partner, ct));
        }

        public async Task<List<AdminPartnerItem>> ListForAdmin(CancellationToken ct = default) =>
            (await repository.FindAllAsync(p => !p.IsDeleted, ct))
                .OrderByDescending(p => p.Id)
                .Select(p => new AdminPartnerItem(
                    p.Id,
                    !string.IsNullOrWhiteSpace(p.FullName) ? p.FullName : (!string.IsNullOrWhiteSpace(p.MobileNumber) ? p.MobileNumber : $"Partner {p.Id}"),
                    p.MobileNumber, p.City, string.IsNullOrWhiteSpace(p.VehicleType) ? null : p.VehicleType, p.ApprovalStatus,
                    string.IsNullOrWhiteSpace(p.ProfilePhoto) ? null : p.ProfilePhoto, PartnerTypes.Normalize(p.PartnerType) ?? PartnerTypes.Standard))
                .ToList();

        private static string? Clean(string? v) => string.IsNullOrWhiteSpace(v) ? null : v.Trim();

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
            var firstDocuments = string.IsNullOrWhiteSpace(partner.PanCard);
            Apply(partner, changes, lockMobile: true);
            CheckLicense(partner, changes, firstDocuments);
            return ToResponse(await repository.UpdateAsync(partner, ct));
        }

        #region Helpers

        /// <summary>
        /// The Documents step (the first save that carries a document, before PanCard was ever stored) needs the driving
        /// license when the partner's vehicle is one that needs it. Other saves, and partners who already submitted
        /// their documents, are never held up by it.
        /// </summary>
        private static void CheckLicense(FieldPartner partner, JsonElement changes, bool firstDocuments)
        {
            if (!firstDocuments || changes.ValueKind != JsonValueKind.Object) return;
            if (!changes.EnumerateObject().Any(f => DocumentFields.Contains(f.Name, StringComparer.OrdinalIgnoreCase))) return;
            if (NeedsDrivingLicense(partner.VehicleType) && string.IsNullOrWhiteSpace(partner.DrivingLicense))
                throw new ValidationException($"Driving license is required for a {partner.VehicleType.Trim()}.");
        }

        private async Task<FieldPartner?> FindMine(string mobileNumber, CancellationToken ct)
        {
            // Same rule as the rest of Konnet ("mine" = same last 10 digits), so a partner an Admin added as 9876543210 is
            // found when they sign in as 919876543210.
            var key = KonnetCaller.PhoneKey(mobileNumber);
            var id = (await repository.FindAllAsync(p => !p.IsDeleted, ct))
                .Where(p => p.MobileNumber == mobileNumber || (key is not null && KonnetCaller.PhoneKey(p.MobileNumber) == key))
                .OrderBy(p => p.Id).Select(p => (int?)p.Id).FirstOrDefault();
            return id is null ? null : await repository.FindByIdAsync(id.Value, ct);
        }

        // Required strings start empty (the columns are NOT NULL); optional ones stay null.
        internal static FieldPartner NewDraft(string mobileNumber)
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
                // A partner whose vehicle needs no driving license is not "missing" one.
                .Where(p => p.Name != nameof(FieldPartner.DrivingLicense) || NeedsDrivingLicense(partner.VehicleType))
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
