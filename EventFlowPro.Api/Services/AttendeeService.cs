using EventFlowPro.Api.Data;
using EventFlowPro.Api.Hubs;
using EventFlowPro.Api.Models;

namespace EventFlowPro.Api.Services
{
    public interface IAttendeeService
    {
        Task<AttendeeStatusDto> CheckoutAsync(int attendeeId, string operatorName, int? eventId = null);
    }

    public class AttendeeService : IAttendeeService
    {
        private readonly EventFlowDbContext _db;
        private readonly IHubContext<StatsHub> _hub;
        private readonly IReportService _reports;

        public AttendeeService(EventFlowDbContext db, IHubContext<StatsHub> hub, IReportService reports)
        { _db = db; _hub = hub; _reports = reports; }

        public async Task<AttendeeStatusDto> CheckoutAsync(int attendeeId, string operatorName, int? eventId = null)
        {
            var attendee = await _db.Attendees.FirstOrDefaultAsync(a => a.Id == attendeeId);
            if (attendee == null) throw new KeyNotFoundException("Attendee not found");

            // Determine the check-in record
            CheckIn? ci = null;
            if (eventId.HasValue)
            {
                ci = await _db.CheckIns.FirstOrDefaultAsync(c => c.AttendeeId == attendeeId && c.EventId == eventId.Value);
                if (ci == null) throw new InvalidOperationException("Attendee is not checked in for this event");
            }
            else
            {
                var cis = await _db.CheckIns.Where(c => c.AttendeeId == attendeeId).OrderByDescending(c => c.CheckInTime).ToListAsync();
                if (cis.Count == 0) throw new InvalidOperationException("Attendee is not currently checked in");
                if (cis.Count > 1) throw new InvalidOperationException("Multiple active check-ins found. Specify eventId.");
                ci = cis[0];
                eventId = ci.EventId;
            }

            // Remove check-in (checkout)
            _db.CheckIns.Remove(ci!);
            // Optional: set audit fields on attendee (not event-specific but useful)
            attendee.CheckedOutAt = DateTime.UtcNow;
            attendee.CheckedOutBy = operatorName;

            try
            {
                await _db.SaveChangesAsync();
            }
            catch (DbUpdateConcurrencyException)
            {
                // Another process modified the row
                throw new ConcurrencyException("Concurrency conflict during checkout");
            }

            // Activity log
            _db.ActivityLogs.Add(new ActivityLog
            {
                Type = "Checkout",
                Message = $"Attendee {attendee.Name} checked out by {operatorName}",
                CreatedAt = DateTime.UtcNow,
                EventId = eventId,
                AttendeeId = attendeeId
            });
            await _db.SaveChangesAsync();

            await BroadcastStats();
            await StatsHub.BroadcastActivityAsync(_hub, new { type = "Checkout", eventId, attendeeId, at = DateTime.UtcNow });

            // Build status DTO (CheckedIn false for this event)
            return new AttendeeStatusDto(attendee.Id, attendee.Name, false, null, attendee.CheckedOutAt, attendee.CheckedOutBy);
        }

        private async Task BroadcastStats()
        {
            var counts = await _reports.GetCountsAsync();
            var byCat = await _reports.GetEventsByCategoryAsync();
            await StatsHub.BroadcastStatsAsync(_hub, new { totalEvents = counts.events, totalAttendees = counts.attendees, totalCheckIns = counts.checkIns, eventsByCategory = byCat });
        }
    }

    public class ConcurrencyException : Exception
    {
        public ConcurrencyException(string message) : base(message) { }
    }
}