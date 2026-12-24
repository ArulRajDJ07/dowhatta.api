using DoWhatta.API.Product.Data.Konnet.Repositories.Interfaces;
using DoWhatta.Platform.Core.DependencyInjection;
using DoWhatta.Platform.Entities;

namespace DoWhatta.API.Product.Apps.Konnet.Features.LiveLocation
{
    public sealed record LiveLocationStatus(bool Sharing, DateTime? ConsentedAt, bool OnATask);

    public sealed record SharedPosition(int FieldPartnerId, string? FieldPartnerName, decimal Latitude, decimal Longitude,
        decimal? AccuracyMeters, DateTime RecordedAt, int TaskId, string TaskTitle);

    public enum ShareResult { Saved, NoConsent, NotOnATask, BadPosition }

    public interface ILiveLocationService : IscopedService
    {
        Task<LiveLocationStatus> Status(FieldPartner partner, DateTime now, CancellationToken ct = default);
        Task Consent(FieldPartner partner, DateTime now, CancellationToken ct = default);
        /// <summary>Withdraws consent and deletes the stored position.</summary>
        Task Withdraw(FieldPartner partner, CancellationToken ct = default);
        Task<ShareResult> Share(FieldPartner partner, decimal latitude, decimal longitude, decimal? accuracy, DateTime now, CancellationToken ct = default);
        /// <summary>Deletes the partner's stored position (keeps consent) when they no longer have a task under way.</summary>
        Task ForgetIfIdle(int fieldPartnerId, DateTime now, CancellationToken ct = default);
        /// <summary>Positions of partners who consented, are on a task now and shared within <see cref="LiveLocationService.FreshFor"/>.</summary>
        Task<List<SharedPosition>> ForAdmin(DateTime now, CancellationToken ct = default);
    }

    /// <summary>
    /// Live location rules. Personal data, so: a position is stored only with the partner's consent and only while they have
    /// a task under way today; only the latest position is kept; Admin (of the same organization, by the data filter) reads
    /// it and only while fresh; stale positions are deleted when next seen.
    /// </summary>
    public sealed class LiveLocationService(
        IFieldPartnerLocationRepository locations, IPartnerTaskRepository tasks, IFieldPartnerRepository partners) : ILiveLocationService
    {
        /// <summary>A position older than this is not shown, and is deleted.</summary>
        public static readonly TimeSpan FreshFor = TimeSpan.FromMinutes(10);

        public static readonly string[] UnderWay = { "In Progress", "Check-in" };

        public async Task<LiveLocationStatus> Status(FieldPartner partner, DateTime now, CancellationToken ct = default)
        {
            var row = await Row(partner.Id, ct);
            return new LiveLocationStatus(row is not null, row?.ConsentedAt, (await ActiveTask(partner.Id, now, ct)) is not null);
        }

        public async Task Consent(FieldPartner partner, DateTime now, CancellationToken ct = default)
        {
            if (await Row(partner.Id, ct) is not null) return;
            await locations.AddAsync(new FieldPartnerLocation { FieldPartnerId = partner.Id, ConsentedAt = now }, ct);
        }

        public async Task Withdraw(FieldPartner partner, CancellationToken ct = default)
        {
            if (await Row(partner.Id, ct) is { } row) await locations.DeleteAsync(await locations.FindByIdAsync(row.Id, ct), ct);
        }

        public async Task<ShareResult> Share(FieldPartner partner, decimal latitude, decimal longitude, decimal? accuracy, DateTime now, CancellationToken ct = default)
        {
            if (latitude is < -90 or > 90 || longitude is < -180 or > 180 || (latitude == 0 && longitude == 0)) return ShareResult.BadPosition;
            var row = await Row(partner.Id, ct);
            if (row is null) return ShareResult.NoConsent;
            if (await ActiveTask(partner.Id, now, ct) is null)
            {
                await Clear(row, ct);
                return ShareResult.NotOnATask;
            }
            row = await locations.FindByIdAsync(row.Id, ct);
            row.Latitude = Math.Round(latitude, 6);
            row.Longitude = Math.Round(longitude, 6);
            row.AccuracyMeters = accuracy is { } a && a >= 0 ? Math.Min(Math.Round(a, 1), 9999999m) : null;
            row.RecordedAt = now;
            await locations.UpdateAsync(row, ct);
            return ShareResult.Saved;
        }

        public async Task ForgetIfIdle(int fieldPartnerId, DateTime now, CancellationToken ct = default)
        {
            if (await Row(fieldPartnerId, ct) is { RecordedAt: not null } row && await ActiveTask(fieldPartnerId, now, ct) is null)
                await Clear(row, ct);
        }

        public async Task<List<SharedPosition>> ForAdmin(DateTime now, CancellationToken ct = default)
        {
            var result = new List<SharedPosition>();
            foreach (var row in (await locations.FindAllAsync(l => l.RecordedAt != null, ct)).ToList())
            {
                if (now - row.RecordedAt!.Value > FreshFor) { await Clear(row, ct); continue; }
                var task = await ActiveTask(row.FieldPartnerId, now, ct);
                if (task is null) { await Clear(row, ct); continue; }
                var name = (await partners.FindAllAsync(p => p.Id == row.FieldPartnerId && !p.IsDeleted, ct)).FirstOrDefault()?.FullName;
                result.Add(new SharedPosition(row.FieldPartnerId, name, row.Latitude!.Value, row.Longitude!.Value, row.AccuracyMeters, row.RecordedAt.Value, task.Id, task.Title));
            }
            return result.OrderBy(r => r.FieldPartnerName).ToList();
        }

        private async Task<FieldPartnerLocation?> Row(int fieldPartnerId, CancellationToken ct) =>
            (await locations.FindAllAsync(l => l.FieldPartnerId == fieldPartnerId, ct)).FirstOrDefault();

        private async Task<PartnerTask?> ActiveTask(int fieldPartnerId, DateTime now, CancellationToken ct) =>
            (await tasks.FindAllAsync(t => t.FieldPartnerId == fieldPartnerId && UnderWay.Contains(t.Status), ct))
                // "Today" for a partner in any time zone: within a day of the server's UTC date.
                .Where(t => Math.Abs((t.ScheduledDate.Date - now.Date).TotalDays) <= 1).OrderBy(t => t.Id).FirstOrDefault();

        /// <summary>Forgets the position but keeps the consent row.</summary>
        private async Task Clear(FieldPartnerLocation row, CancellationToken ct)
        {
            row = await locations.FindByIdAsync(row.Id, ct);   // the lookup copies are untracked; update the tracked one
            row.Latitude = row.Longitude = row.AccuracyMeters = null;
            row.RecordedAt = null;
            await locations.UpdateAsync(row, ct);
        }
    }
}
