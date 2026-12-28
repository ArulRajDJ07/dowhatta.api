using DoWhatta.API.Product.Apps.Konnet.Features.LiveLocation;
using DoWhatta.API.Product.Data.Konnet.Repositories.Interfaces;
using DoWhatta.Platform.Core.DependencyInjection;
using DoWhatta.Platform.Entities;

namespace DoWhatta.API.Product.Apps.Konnet.Features.Home
{
    /// <summary>One partner card in the Admin's partner list. No phone, bank or ID details: those stay on GetAll and the detail.</summary>
    public sealed record PartnerListItem(int Id, string FullName, string? City, string? PhotoFileId, string ApprovalStatus,
        int Completed, int Total, int Percent, string? CurrentTask, string Summary, string PartnerType = "Standard");

    public sealed record PartnerDetailProfile(int Id, string FullName, string? MobileNumber, string? City, string? VehicleType, string? PhotoFileId, string ApprovalStatus);

    /// <summary>Where the partner is now. Present only when they consented, have a task under way and shared a fresh position.</summary>
    public sealed record PartnerNow(decimal Latitude, decimal Longitude, decimal? AccuracyMeters, DateTime RecordedAt);

    /// <summary>One partner's page for the Admin: who they are, today's progress, all their tasks and, when shared, where they are.</summary>
    public sealed record PartnerDetail(DateTime Date, PartnerDetailProfile Profile, TaskProgress TodayProgress, TaskProgress OverallProgress,
        HomeTask? CurrentTask, List<HomeTask> TodayTasks, List<HomeTask> Tasks, PartnerNow? Location);

    public interface IAdminPartnerOverviewService : IscopedService
    {
        Task<List<PartnerListItem>> List(DateTime date, CancellationToken ct = default);
        /// <summary>Null when there is no such partner in the caller's organization.</summary>
        Task<PartnerDetail?> Detail(int partnerId, DateTime date, DateTime now, CancellationToken ct = default);
    }

    /// <summary>
    /// Reads for the Admin's partner list and partner page. Admin only (the controller checks); the repositories limit it to
    /// the caller's organization. Live position goes through <see cref="ILiveLocationService"/>, so its consent and freshness rules apply.
    /// </summary>
    public sealed class AdminPartnerOverviewService(
        IFieldPartnerRepository partners, IPartnerTaskRepository tasks, IKonnetHomeService home, ILiveLocationService live) : IAdminPartnerOverviewService
    {
        public async Task<List<PartnerListItem>> List(DateTime date, CancellationToken ct = default)
        {
            var day = date.Date;
            var all = (await partners.FindAllAsync(p => !p.IsDeleted, ct)).OrderBy(p => p.FullName).ToList();
            var today = (await tasks.FindAllAsync(t => t.ScheduledDate >= day && t.ScheduledDate < day.AddDays(1), ct)).ToList();
            return all.Select(p =>
            {
                var mine = today.Where(t => t.FieldPartnerId == p.Id).ToList();
                var progress = AdminPartnerOverview.Progress(mine);
                var current = AdminPartnerOverview.Current(mine);
                return new PartnerListItem(p.Id, p.FullName, p.City, Photo(p), p.ApprovalStatus, progress.Completed, progress.Total, progress.Percent,
                    current?.Title, AdminPartnerOverview.Summary(progress, current),
                    PartnerTypes.Normalize(p.PartnerType) ?? PartnerTypes.Standard);
            }).ToList();
        }

        public async Task<PartnerDetail?> Detail(int partnerId, DateTime date, DateTime now, CancellationToken ct = default)
        {
            var day = date.Date;
            var partner = (await partners.FindAllAsync(p => p.Id == partnerId && !p.IsDeleted, ct)).FirstOrDefault();
            if (partner is null) return null;

            var all = await home.MyTasksFor(partnerId, ct);
            var today = all.Where(t => t.ScheduledDate.Date == day).ToList();
            var current = all.FirstOrDefault(t => LiveLocationService.UnderWay.Contains(t.Status, StringComparer.OrdinalIgnoreCase) && t.ScheduledDate.Date == day);

            var position = (await live.ForAdmin(now, ct)).FirstOrDefault(p => p.FieldPartnerId == partnerId);
            return new PartnerDetail(day,
                new PartnerDetailProfile(partner.Id, partner.FullName, partner.MobileNumber, partner.City, partner.VehicleType, Photo(partner), partner.ApprovalStatus),
                Progress(today), Progress(all), current, today, all,
                position is null ? null : new PartnerNow(position.Latitude, position.Longitude, position.AccuracyMeters, position.RecordedAt));
        }

        private static string? Photo(FieldPartner p) => string.IsNullOrWhiteSpace(p.ProfilePhoto) ? null : p.ProfilePhoto;

        private static TaskProgress Progress(List<HomeTask> list)
        {
            var done = list.Count(t => string.Equals(t.Status, KonnetHomeService.Completed, StringComparison.OrdinalIgnoreCase));
            return new TaskProgress(done, list.Count, list.Count == 0 ? 0 : (int)Math.Round(100.0 * done / list.Count));
        }
    }

    /// <summary>Shared arithmetic for the Admin's day-of-work views.</summary>
    public static class AdminPartnerOverview
    {
        public static TaskProgress Progress(List<PartnerTask> list)
        {
            var done = list.Count(t => string.Equals(t.Status, KonnetHomeService.Completed, StringComparison.OrdinalIgnoreCase));
            return new TaskProgress(done, list.Count, list.Count == 0 ? 0 : (int)Math.Round(100.0 * done / list.Count));
        }

        /// <summary>The task under way (In Progress or Check-in), earliest first.</summary>
        public static PartnerTask? Current(List<PartnerTask> list) =>
            list.Where(t => LiveLocationService.UnderWay.Contains(t.Status, StringComparer.OrdinalIgnoreCase))
                .OrderBy(t => t.StartTime ?? TimeSpan.MaxValue).ThenBy(t => t.Id).FirstOrDefault();

        /// <summary>"3 of 5 tasks done" or "No tasks today", plus " · On: title" while a task is under way.</summary>
        public static string Summary(TaskProgress progress, PartnerTask? current)
        {
            var text = progress.Total == 0 ? "No tasks today" : $"{progress.Completed} of {progress.Total} tasks done";
            return current is null ? text : $"{text} · On: {current.Title}";
        }

        /// <summary>Approved partners with their day's progress, busiest first then by name.</summary>
        public static List<PartnerActivityRow> Activity(List<FieldPartner> partners, List<PartnerTask> today) =>
            partners.Where(p => string.Equals(p.ApprovalStatus, ApprovalStatuses.Approved, StringComparison.OrdinalIgnoreCase))
                .Select(p =>
                {
                    var mine = today.Where(t => t.FieldPartnerId == p.Id).ToList();
                    var progress = Progress(mine);
                    return new PartnerActivityRow(p.Id, p.FullName, p.City, string.IsNullOrWhiteSpace(p.ProfilePhoto) ? null : p.ProfilePhoto,
                        progress.Completed, progress.Total, progress.Percent, Current(mine)?.Title);
                })
                .OrderByDescending(r => r.Total).ThenBy(r => r.FullName).ToList();
    }
}
