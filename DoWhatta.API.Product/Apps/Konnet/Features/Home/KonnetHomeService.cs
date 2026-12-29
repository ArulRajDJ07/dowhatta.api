using DoWhatta.API.Product.Apps.Konnet.Features.Bookings;
using DoWhatta.API.Product.Data.Konnet.Repositories.Interfaces;
using DoWhatta.Platform.Core.DependencyInjection;
using DoWhatta.Platform.Entities;

namespace DoWhatta.API.Product.Apps.Konnet.Features.Home
{
    #region Models

    public sealed record HomeTask(int Id, string Title, string TaskType, string Status, DateTime ScheduledDate, TimeSpan? StartTime, TimeSpan? EndTime,
        string? Location, string? Address, decimal? Latitude, decimal? Longitude, int? ApartmentId, string? ApartmentName);

    public sealed record HomeApartment(int Id, string ApartmentName, string? City, string? ContactPerson, string? ContactNumber,
        bool IsListingEnabled, bool IsSuspended, DateTime? ValidTo, string? Photos = null);

    public sealed record TaskProgress(int Completed, int Total, int Percent);

    public sealed record FieldPartnerHomeProfile(int Id, string FullName, string? City, string? VehicleType);

    /// <summary>
    /// The field partner home: today's progress (completed of today's tasks), the next task to do, today's tasks,
    /// upcoming tasks and the apartments this partner added. <see cref="Profile"/> is null when the signed-in number
    /// has no field partner record yet (onboarding not finished); the lists are then empty.
    /// </summary>
    public sealed record FieldPartnerHome(DateTime Date, FieldPartnerHomeProfile? Profile, TaskProgress TodayProgress, HomeTask? NextTask,
        List<HomeTask> MyTasks, List<HomeTask> UpcomingTasks, List<HomeApartment> MyApartments, int ApartmentsAdded);

    public sealed record HomeBooking(int Id, DateTime BookingDate, string TimeSlot, string Status, decimal Amount,
        int ApartmentId, string? ApartmentName, int BrandId, string? BrandName, int EventId, string? EventName,
        bool CanCancel = false, decimal CancelCharge = 0, string? CancelNote = null, bool CanConfirm = false, bool CanDecline = false);

    public sealed record ApartmentPartnerSummary(int Apartments, int Listed, int UpcomingBookings, int PendingBookings, decimal UpcomingAmount);

    /// <summary>
    /// The apartment partner home: the partner's apartments (by contact number) with their listing state, upcoming
    /// bookings for them, and counts.
    /// </summary>
    public sealed record ApartmentPartnerHome(DateTime Date, ApartmentPartnerSummary Summary, List<HomeApartment> MyApartments, List<HomeBooking> UpcomingBookings);

    /// <summary>
    /// The brand partner's bookings that are still on, from today: Pending and Confirmed (a booking ended by the brand or declined
    /// by the apartment is Cancelled and is not counted). UpcomingAmount adds both kinds.
    /// </summary>
    public sealed record BrandPartnerSummary(int UpcomingBookings, int Pending, int Confirmed, decimal UpcomingAmount);

    /// <summary>The brand partner's home: the summary for the brands that have the caller's number as phone. All zero when there is none.</summary>
    public sealed record BrandPartnerHome(DateTime Date, BrandPartnerSummary Summary);

    public sealed record PartnerLocation(int TaskId, int FieldPartnerId, string? FieldPartnerName, string Title, string Status, decimal Latitude, decimal Longitude);

    public sealed record AdminCounts(int FieldPartnerCount, int ApartmentCount, int ApartmentPartnerCount, int BrandPartnerCount, int PendingApprovals, int ApartmentChangesNeedingAttention = 0);

    /// <summary>
    /// The admin dashboard: partner counts, today's task progress across partners, and today's task locations for the
    /// map. There is no live GPS feed yet, so <see cref="LiveLocations"/> are the locations of today's tasks.
    /// ApartmentPartnerCount counts distinct apartment contact numbers, as apartment partners have no table of their own.
    /// </summary>
    public sealed record AdminHome(DateTime Date, AdminCounts Counts, TaskProgress TodayProgress, List<PartnerLocation> LiveLocations,
        PartnerTrend? FieldPartnerTrend = null, List<PartnerActivityRow>? PartnerActivity = null, List<TodayTaskRow>? TodayTasks = null);

    /// <summary>One of today's tasks for the Admin's "Today's tasks" panel. Unlike <see cref="PartnerLocation"/> it does not need coordinates.</summary>
    public sealed record TodayTaskRow(int TaskId, int FieldPartnerId, string? FieldPartnerName, string Title, string Status);

    /// <summary>
    /// New field partners in the 7 days up to and including the day, against the 7 days before. Direction is "up", "down" or
    /// "flat" and drives the arrow beside the partner count.
    /// </summary>
    public sealed record PartnerTrend(int NewThisWeek, int NewLastWeek, int Change, string Direction);

    /// <summary>One approved partner's day: tasks completed of tasks scheduled, and the task they are on now (In Progress or Check-in).</summary>
    public sealed record PartnerActivityRow(int PartnerId, string FullName, string? City, string? PhotoFileId, int Completed, int Total, int Percent, string? CurrentTask);

    #endregion

    public interface IKonnetHomeService
    {
        Task<FieldPartnerHome> FieldPartner(KonnetCaller caller, DateTime date, CancellationToken ct = default);
        Task<ApartmentPartnerHome> ApartmentPartner(KonnetCaller caller, DateTime date, CancellationToken ct = default);
        Task<AdminHome> Admin(DateTime date, CancellationToken ct = default);
        Task<BrandPartnerHome> BrandPartner(KonnetCaller caller, DateTime date, CancellationToken ct = default);

        /// <summary>The caller's field partner record, by mobile number. Null when there is none.</summary>
        Task<FieldPartner?> FindFieldPartner(KonnetCaller caller, CancellationToken ct = default);

        /// <summary>The caller's tasks (as field partner), newest scheduled last.</summary>
        Task<List<HomeTask>> MyTasks(KonnetCaller caller, CancellationToken ct = default);

        /// <summary>All tasks of one field partner, as home tasks.</summary>
        Task<List<HomeTask>> MyTasksFor(int fieldPartnerId, CancellationToken ct = default);

        /// <summary>
        /// Bookings that concern the caller: for apartments with their number as contact (apartment partner), and for
        /// brands with their number as phone (brand partner). Newest booking date first.
        /// </summary>
        Task<List<HomeBooking>> MyBookings(KonnetCaller caller, CancellationToken ct = default);

        /// <summary>Apartments whose latest availability has listing on and is not suspended, and that an Admin (or a Trusted partner's add) has approved.</summary>
        Task<List<Apartments>> ListedApartments(CancellationToken ct = default);

        /// <summary>Apartments that are the caller's: added by them as field partner, or with their number as contact.</summary>
        Task<List<Apartments>> MyApartments(KonnetCaller caller, CancellationToken ct = default);
    }

    /// <summary>
    /// Data for the role home pages and the admin dashboard. Everything is read through the repositories, so it is
    /// limited to the caller's organization. The day is the date passed in (the app's local date); the controller
    /// defaults it to today in UTC.
    /// </summary>
    public sealed class KonnetHomeService(
        IFieldPartnerRepository fieldPartners,
        IPartnerTaskRepository tasks,
        IApartmentsRepository apartments,
        IApartmentAvailabilityRepository availability,
        IBookingRepository bookings,
        IBrandRepository brands,
        IEventRepository events,
        IConfiguration? config = null,
        IApartmentChangeRepository? apartmentChanges = null) : IKonnetHomeService, IscopedService
    {
        public const string Completed = "Completed";
        public const string Pending = "Pending";
        private const int UpcomingLimit = 10;

        public async Task<FieldPartnerHome> FieldPartner(KonnetCaller caller, DateTime date, CancellationToken ct = default)
        {
            var day = date.Date;
            var partner = await FindFieldPartner(caller, ct);
            if (partner is null)
                return new FieldPartnerHome(day, null, new TaskProgress(0, 0, 0), null, new(), new(), new(), 0);

            var all = (await tasks.FindAllAsync(t => t.FieldPartnerId == partner.Id, ct)).ToList();
            var apartmentNames = await ApartmentNames(all.Where(t => t.ApartmentId.HasValue).Select(t => t.ApartmentId!.Value), ct);

            var today = all.Where(t => t.ScheduledDate.Date == day).OrderBy(t => t.StartTime ?? TimeSpan.MaxValue).ThenBy(t => t.Id).ToList();
            var next = all
                .Where(t => t.ScheduledDate.Date >= day && !IsCompleted(t))
                .OrderBy(t => t.ScheduledDate.Date).ThenBy(t => t.StartTime ?? TimeSpan.MaxValue).ThenBy(t => t.Id)
                .FirstOrDefault();
            var upcoming = all.Where(t => t.ScheduledDate.Date > day && !IsCompleted(t))
                .OrderBy(t => t.ScheduledDate.Date).ThenBy(t => t.StartTime ?? TimeSpan.MaxValue).ThenBy(t => t.Id)
                .Take(UpcomingLimit).ToList();

            var mine = (await apartments.FindAllAsync(a => a.FieldPartnerID == partner.Id && !a.IsDeleted, ct)).ToList();
            var homeApartments = await WithListing(mine, ct);

            return new FieldPartnerHome(
                day,
                new FieldPartnerHomeProfile(partner.Id, partner.FullName, partner.City, partner.VehicleType),
                Progress(today),
                next is null ? null : ToTask(next, apartmentNames),
                today.Select(t => ToTask(t, apartmentNames)).ToList(),
                upcoming.Select(t => ToTask(t, apartmentNames)).ToList(),
                homeApartments,
                mine.Count);
        }

        public async Task<ApartmentPartnerHome> ApartmentPartner(KonnetCaller caller, DateTime date, CancellationToken ct = default)
        {
            var day = date.Date;
            var mine = caller.Mobile is null
                ? new List<Apartments>()
                : (await apartments.FindAllAsync(a => !a.IsDeleted, ct)).Where(a => caller.IsMine(a.ContactNumber)).ToList();
            var homeApartments = await WithListing(mine, ct);

            var ids = mine.Select(a => a.Id).ToHashSet();
            var upcoming = ids.Count == 0
                ? new List<Booking>()
                // Upcoming = still on: Pending (waiting for the partner) and Confirmed. A Cancelled booking (the brand cancelled,
                // or the partner declined it, which ends as Cancelled) is not upcoming and adds nothing to the amount.
                : (await bookings.FindAllAsync(b => ids.Contains(b.ApartmentId) && b.BookingDate >= day, ct))
                    .Where(b => !BookingResponseRules.IsCancelled(b.Status))
                    .OrderBy(b => b.BookingDate).ThenBy(b => b.Id).ToList();

            var brandNames = (await brands.FindAllAsync(ct)).ToDictionary(b => b.Id, b => b.BrandName);
            var eventNames = (await events.FindAllAsync(ct)).ToDictionary(e => e.Id, e => e.EventName);
            var apartmentNames = mine.ToDictionary(a => a.Id, a => a.ApartmentName);

            var summary = new ApartmentPartnerSummary(
                mine.Count,
                homeApartments.Count(a => a.IsListingEnabled && !a.IsSuspended),
                upcoming.Count,
                upcoming.Count(b => string.Equals(b.Status, Pending, StringComparison.OrdinalIgnoreCase)),
                upcoming.Sum(b => b.Amount));

            return new ApartmentPartnerHome(day, summary, homeApartments,
                upcoming.Take(UpcomingLimit).Select(b => new HomeBooking(b.Id, b.BookingDate, b.TimeSlot, b.Status, b.Amount,
                    b.ApartmentId, apartmentNames.GetValueOrDefault(b.ApartmentId),
                    b.BrandId, brandNames.GetValueOrDefault(b.BrandId),
                    b.EventId, eventNames.GetValueOrDefault(b.EventId))).ToList());
        }

        public async Task<BrandPartnerHome> BrandPartner(KonnetCaller caller, DateTime date, CancellationToken ct = default)
        {
            var day = date.Date;
            var myBrandIds = caller.Mobile is null
                ? new HashSet<int>()
                : (await brands.FindAllAsync(ct)).Where(b => caller.IsMine(b.Phone)).Select(b => b.Id).ToHashSet();
            var upcoming = myBrandIds.Count == 0
                ? new List<Booking>()
                : (await bookings.FindAllAsync(b => myBrandIds.Contains(b.BrandId) && b.BookingDate >= day, ct))
                    .Where(b => !DoWhatta.API.Product.Apps.Konnet.Features.Bookings.BookingResponseRules.IsCancelled(b.Status)).ToList();
            return new BrandPartnerHome(day, new BrandPartnerSummary(
                upcoming.Count,
                upcoming.Count(b => DoWhatta.API.Product.Apps.Konnet.Features.Bookings.BookingResponseRules.IsPending(b.Status)),
                upcoming.Count(b => DoWhatta.API.Product.Apps.Konnet.Features.Bookings.BookingResponseRules.IsConfirmed(b.Status)),
                upcoming.Sum(b => b.Amount)));
        }

        public async Task<AdminHome> Admin(DateTime date, CancellationToken ct = default)
        {
            var day = date.Date;
            var partners = (await fieldPartners.FindAllAsync(p => !p.IsDeleted, ct)).ToList();
            var allApartments = (await apartments.FindAllAsync(a => !a.IsDeleted, ct)).ToList();
            var allBrands = (await brands.FindAllAsync(ct)).ToList();
            var today = (await tasks.FindAllAsync(t => t.ScheduledDate >= day && t.ScheduledDate < day.AddDays(1), ct)).ToList();
            var names = partners.ToDictionary(p => p.Id, p => p.FullName);

            var counts = new AdminCounts(
                partners.Count,
                allApartments.Count,
                allApartments.Select(a => KonnetCaller.PhoneKey(a.ContactNumber)).Where(k => k is not null).Distinct().Count(),
                allBrands.Count,
                allBrands.Count(b => string.Equals(b.Status, Pending, StringComparison.OrdinalIgnoreCase)),
                apartmentChanges is null ? 0 : (await apartmentChanges.FindAllAsync(c => c.ReviewedAt == null, ct)).Count());

            var locations = today
                .Where(t => t.Latitude.HasValue && t.Longitude.HasValue)
                .Select(t => new PartnerLocation(t.Id, t.FieldPartnerId, names.GetValueOrDefault(t.FieldPartnerId), t.Title, t.Status, t.Latitude!.Value, t.Longitude!.Value))
                .ToList();

            // Every task of the day, with or without coordinates: the panel and the counts must agree.
            var todayRows = today.OrderBy(t => t.StartTime ?? TimeSpan.MaxValue).ThenBy(t => t.Id)
                .Select(t => new TodayTaskRow(t.Id, t.FieldPartnerId, names.GetValueOrDefault(t.FieldPartnerId), t.Title, t.Status)).ToList();

            return new AdminHome(day, counts, Progress(today), locations, Trend(partners, day), AdminPartnerOverview.Activity(partners, today), todayRows);
        }

        private static PartnerTrend Trend(List<FieldPartner> partners, DateTime day)
        {
            var end = day.AddDays(1);
            int Between(DateTime from, DateTime to) => partners.Count(p => p.CreatedAt is { } c && c.UtcDateTime >= from && c.UtcDateTime < to);
            var thisWeek = Between(end.AddDays(-7), end);
            var lastWeek = Between(end.AddDays(-14), end.AddDays(-7));
            return new PartnerTrend(thisWeek, lastWeek, thisWeek - lastWeek, thisWeek > lastWeek ? "up" : thisWeek < lastWeek ? "down" : "flat");
        }

        public async Task<FieldPartner?> FindFieldPartner(KonnetCaller caller, CancellationToken ct = default)
        {
            if (caller.Mobile is null) return null;
            return (await fieldPartners.FindAllAsync(p => !p.IsDeleted, ct))
                .Where(p => caller.IsMine(p.MobileNumber))
                .OrderBy(p => p.Id)
                .FirstOrDefault();
        }

        public async Task<List<HomeTask>> MyTasks(KonnetCaller caller, CancellationToken ct = default)
        {
            var partner = await FindFieldPartner(caller, ct);
            return partner is null ? new() : await MyTasksFor(partner.Id, ct);
        }

        public async Task<List<HomeTask>> MyTasksFor(int fieldPartnerId, CancellationToken ct = default)
        {
            var mine = (await tasks.FindAllAsync(t => t.FieldPartnerId == fieldPartnerId, ct)).ToList();
            var apartmentNames = await ApartmentNames(mine.Where(t => t.ApartmentId.HasValue).Select(t => t.ApartmentId!.Value), ct);
            return mine.OrderBy(t => t.ScheduledDate).ThenBy(t => t.StartTime ?? TimeSpan.MaxValue).ThenBy(t => t.Id)
                .Select(t => ToTask(t, apartmentNames)).ToList();
        }

        public async Task<List<Apartments>> MyApartments(KonnetCaller caller, CancellationToken ct = default)
        {
            if (caller.Mobile is null) return new();
            var partner = await FindFieldPartner(caller, ct);
            return (await apartments.FindAllAsync(a => !a.IsDeleted, ct))
                .Where(a => (partner is not null && a.FieldPartnerID == partner.Id) || caller.IsMine(a.ContactNumber))
                .OrderBy(a => a.ApartmentName)
                .ToList();
        }

        public async Task<List<HomeBooking>> MyBookings(KonnetCaller caller, CancellationToken ct = default)
        {
            if (caller.Mobile is null) return new();
            var allApartments = (await apartments.FindAllAsync(ct)).ToList();
            var allBrands = (await brands.FindAllAsync(ct)).ToList();
            var myApartmentIds = allApartments.Where(a => !a.IsDeleted && caller.IsMine(a.ContactNumber)).Select(a => a.Id).ToHashSet();
            var myBrandIds = allBrands.Where(b => caller.IsMine(b.Phone)).Select(b => b.Id).ToHashSet();
            if (myApartmentIds.Count == 0 && myBrandIds.Count == 0) return new();

            var list = (await bookings.FindAllAsync(b => myApartmentIds.Contains(b.ApartmentId) || myBrandIds.Contains(b.BrandId), ct)).ToList();
            var apartmentNames = allApartments.ToDictionary(a => a.Id, a => a.ApartmentName);
            var brandNames = allBrands.ToDictionary(b => b.Id, b => b.BrandName);
            var eventNames = (await events.FindAllAsync(ct)).ToDictionary(e => e.Id, e => e.EventName);
            var today = DoWhatta.API.Product.Apps.Konnet.Features.Bookings.BookingClock.Today(config?[DoWhatta.API.Product.Apps.Konnet.Features.Bookings.BookingClock.Setting]);
            var policy = DoWhatta.API.Product.Apps.Konnet.Features.Bookings.CancellationPolicy.From(config);
            var zone = config?[DoWhatta.API.Product.Apps.Konnet.Features.Bookings.BookingClock.Setting];
            return list.OrderByDescending(b => b.BookingDate).ThenByDescending(b => b.Id)
                .Select(b =>
                {
                    var mineAsPartner = caller.Is(KonnetCaller.ApartmentPartner) && myApartmentIds.Contains(b.ApartmentId);
                    var canCancel = myBrandIds.Contains(b.BrandId) && !string.Equals(b.Status, "Cancelled", StringComparison.OrdinalIgnoreCase) && b.BookingDate.Date >= today;
                    var charge = canCancel ? DoWhatta.API.Product.Apps.Konnet.Features.Bookings.CancellationPolicy.Charge(b.Amount, b.BookingDate, b.TimeSlot, policy, zone) : 0m;
                    return new HomeBooking(b.Id, b.BookingDate, b.TimeSlot, b.Status, b.Amount,
                        b.ApartmentId, apartmentNames.GetValueOrDefault(b.ApartmentId),
                        b.BrandId, brandNames.GetValueOrDefault(b.BrandId),
                        b.EventId, eventNames.GetValueOrDefault(b.EventId),
                        CanCancel: canCancel, CancelCharge: charge,
                        CancelNote: DoWhatta.API.Product.Apps.Konnet.Features.Bookings.CancellationPolicy.Note(charge, b.Amount, policy),
                        CanConfirm: mineAsPartner && DoWhatta.API.Product.Apps.Konnet.Features.Bookings.BookingResponseRules.CanConfirm(b.Status, b.BookingDate, today),
                        CanDecline: mineAsPartner && DoWhatta.API.Product.Apps.Konnet.Features.Bookings.BookingResponseRules.CanDecline(b.Status));
                })
                .ToList();
        }

        public async Task<List<Apartments>> ListedApartments(CancellationToken ct = default)
        {
            var all = (await apartments.FindAllAsync(a => !a.IsDeleted, ct)).ToList();
            return (await WithListing(all, ct))
                .Where(a => a.IsListingEnabled && !a.IsSuspended)
                .Select(a => all.First(x => x.Id == a.Id))
                .Where(a => a.ApprovalStatus == ApprovalStatuses.Approved)
                .ToList();
        }

        #region Helpers

        private static bool IsCompleted(PartnerTask t) => string.Equals(t.Status, Completed, StringComparison.OrdinalIgnoreCase);

        private static TaskProgress Progress(List<PartnerTask> list)
        {
            var done = list.Count(IsCompleted);
            return new TaskProgress(done, list.Count, list.Count == 0 ? 0 : (int)Math.Round(100.0 * done / list.Count));
        }

        private static HomeTask ToTask(PartnerTask t, Dictionary<int, string> apartmentNames) =>
            new(t.Id, t.Title, t.TaskType, t.Status, t.ScheduledDate, t.StartTime, t.EndTime, t.Location, t.Address, t.Latitude, t.Longitude,
                t.ApartmentId, t.ApartmentId.HasValue ? apartmentNames.GetValueOrDefault(t.ApartmentId.Value) : null);

        private async Task<Dictionary<int, string>> ApartmentNames(IEnumerable<int> ids, CancellationToken ct)
        {
            var set = ids.ToHashSet();
            if (set.Count == 0) return new();
            return (await apartments.FindAllAsync(a => set.Contains(a.Id), ct)).ToDictionary(a => a.Id, a => a.ApartmentName);
        }

        // Each apartment with its most recent availability row (listing switched on, suspended, valid until).
        private async Task<List<HomeApartment>> WithListing(List<Apartments> list, CancellationToken ct)
        {
            var ids = list.Select(a => a.Id).ToHashSet();
            var latest = ids.Count == 0
                ? new Dictionary<int, ApartmentAvailability>()
                : (await availability.FindAllAsync(x => ids.Contains(x.ApartmentId), ct))
                    .GroupBy(x => x.ApartmentId)
                    .ToDictionary(g => g.Key, g => g.OrderByDescending(x => x.Id).First());
            return list.OrderBy(a => a.ApartmentName).Select(a =>
            {
                var l = latest.GetValueOrDefault(a.Id);
                return new HomeApartment(a.Id, a.ApartmentName, a.City, a.ContactPerson, a.ContactNumber,
                    l?.IsListingEnabled ?? false, l?.IsSuspended ?? false, l?.ValidTo, a.Photos);
            }).ToList();
        }

        #endregion
    }
}
