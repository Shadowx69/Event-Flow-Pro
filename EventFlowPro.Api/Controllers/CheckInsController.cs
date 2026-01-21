using EventFlowPro.Api.Data;
using EventFlowPro.Api.Models;

namespace EventFlowPro.Api.Controllers
{
    [ApiController]
    [Route("api/checkins")]
    public class CheckInsController : ControllerBase
    {
        private readonly EventFlowDbContext _db;
        private readonly IHubContext<Hubs.StatsHub> _hub;
        private readonly IReportService _reports;
        public CheckInsController(EventFlowDbContext db, IHubContext<Hubs.StatsHub> hub, IReportService reports)
        { _db = db; _hub = hub; _reports = reports; }

        [HttpPost("manual")]
        [Authorize]
        public async Task<ActionResult<CheckInDto>> Manual([FromBody] ManualCheckInRequest req)
        {
            var reg = await _db.Registrations.FindAsync(req.EventId, req.AttendeeId);
            if (reg == null) return NotFound("Registration not found");
            if (await _db.CheckIns.AnyAsync(c => c.EventId == req.EventId && c.AttendeeId == req.AttendeeId))
                return Conflict("Duplicate check-in");

            var ci = new CheckIn { EventId = req.EventId, AttendeeId = req.AttendeeId, CheckInTime = DateTime.UtcNow };
            _db.CheckIns.Add(ci);
            await _db.SaveChangesAsync();
            await BroadcastStats();
            await Hubs.StatsHub.BroadcastActivityAsync(_hub, new { type = "CheckIn", eventId = ci.EventId, attendeeId = ci.AttendeeId, at = ci.CheckInTime });
            return Ok(new CheckInDto(ci.Id, ci.EventId, ci.AttendeeId, ci.CheckInTime));
        }

        [HttpPost("scan")]
        [Authorize]
        public async Task<ActionResult<object>> Scan([FromBody] ScanRequest req)
        {
            // Supported payloads:
            // EFP:REG:{eventId}:{attendeeId}:{guid}
            // EFP:EVENT:{eventId}
            if (string.IsNullOrWhiteSpace(req.Payload)) return BadRequest("Invalid payload");
            var parts = req.Payload.Split(':', StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length < 3 || parts[0] != "EFP") return BadRequest("Unknown QR format");

            if (parts[1] == "REG" && parts.Length >= 5 && int.TryParse(parts[2], out var evId) && int.TryParse(parts[3], out var atId))
            {
                var reg = await _db.Registrations.Include(r => r.Attendee).Include(r => r.Event).FirstOrDefaultAsync(r => r.EventId == evId && r.AttendeeId == atId);
                if (reg == null) return NotFound("Registration not found");
                if (await _db.CheckIns.AnyAsync(c => c.EventId == evId && c.AttendeeId == atId))
                    return Conflict(new { message = "Already checked in", attendee = new { reg.Attendee!.Name, reg.Attendee.Email, reg.Attendee.Phone, reg.Attendee.Company }, ev = new { reg.Event!.Title, reg.EventId } });
                var ci = new CheckIn { EventId = evId, AttendeeId = atId, CheckInTime = DateTime.UtcNow };
                _db.CheckIns.Add(ci);
                await _db.SaveChangesAsync();
                await BroadcastStats();
                await Hubs.StatsHub.BroadcastActivityAsync(_hub, new { type = "CheckIn", eventId = ci.EventId, attendeeId = ci.AttendeeId, at = ci.CheckInTime });
                return Ok(new { message = "Check-in successful", attendee = new { reg.Attendee!.Name, reg.Attendee.Email, reg.Attendee.Phone, reg.Attendee.Company }, ev = new { reg.Event!.Title, reg.EventId }, checkInTime = ci.CheckInTime });
            }
            else if (parts[1] == "EVENT" && parts.Length >= 3 && int.TryParse(parts[2], out var eventId))
            {
                var ev = await _db.Events.Include(e => e.Category).FirstOrDefaultAsync(e => e.Id == eventId);
                if (ev == null) return NotFound("Event not found");
                return Ok(new { eventId = ev.Id, title = ev.Title, date = ev.Date, category = ev.Category!.Name });
            }

            return BadRequest("Unsupported QR payload");
        }

        private async Task BroadcastStats()
        {
            var counts = await _reports.GetCountsAsync();
            var byCat = await _reports.GetEventsByCategoryAsync();
            await Hubs.StatsHub.BroadcastStatsAsync(_hub, new { totalEvents = counts.events, totalAttendees = counts.attendees, totalCheckIns = counts.checkIns, eventsByCategory = byCat });
        }
    }
}