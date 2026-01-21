using EventFlowPro.Api.Data;
using EventFlowPro.Api.Models;

namespace EventFlowPro.Api.Controllers
{
    [ApiController]
    [Route("api/dashboard")]
    [Authorize]
    public class DashboardController : ControllerBase
    {
        private readonly EventFlowDbContext _db;
        private readonly IReportService _reports;
        private readonly ICsvService _csv;
        public DashboardController(EventFlowDbContext db, IReportService reports, ICsvService csv)
        { _db = db; _reports = reports; _csv = csv; }

        [HttpGet("stats")]
        public async Task<ActionResult<StatsResponse>> GetStats()
        {
            var (ev, at, ci) = await _reports.GetCountsAsync();
            var byCat = await _reports.GetEventsByCategoryAsync();
            return Ok(new StatsResponse(ev, at, ci, byCat));
        }

        [HttpGet("activity")]
        public async Task<ActionResult<IEnumerable<ActivityLog>>> GetActivity([FromQuery] int take = 20)
        {
            take = Math.Clamp(take, 1, 100);
            var list = await _db.ActivityLogs.OrderByDescending(a => a.CreatedAt).Take(take).ToListAsync();
            return Ok(list);
        }

        [HttpGet("report/attendance/{eventId}")]
        public async Task<IActionResult> AttendancePdf(int eventId)
        {
            var pdf = await _reports.GenerateAttendancePdfAsync(eventId);
            if (pdf.Length == 0) return NotFound();
            return File(pdf, "application/pdf", $"attendance_event_{eventId}.pdf");
        }

        [HttpGet("export/registrations/{eventId}")]
        public async Task<IActionResult> ExportRegistrationsCsv(int eventId)
        {
            var regs = await _db.Registrations.Include(r => r.Event).Include(r => r.Attendee)
                .Where(r => r.EventId == eventId).ToListAsync();
            if (!regs.Any()) return NotFound();
            var bytes = await _csv.ExportRegistrationsAsync(regs);
            return File(bytes, "text/csv", $"event_{eventId}_registrations.csv");
        }

        [HttpGet("checkins/by-event")]
        public async Task<ActionResult<IEnumerable<CheckInsByEventDto>>> GetCheckInsByEvent()
        {
            var rows = await _db.CheckIns
                .Select(ci => new
                {
                    ci.EventId,
                    EventTitle = ci.Registration!.Event!.Title,
                    EventDate = ci.Registration!.Event!.Date,
                    AttendeeId = ci.AttendeeId,
                    AttendeeName = ci.Registration!.Attendee!.Name,
                    AttendeeEmail = ci.Registration!.Attendee!.Email
                })
                .ToListAsync();

            var grouped = rows
                .GroupBy(r => new { r.EventId, r.EventTitle, r.EventDate })
                .Select(g => new CheckInsByEventDto(
                    g.Key.EventId,
                    g.Key.EventTitle,
                    g.Key.EventDate,
                    g.Select(a => new CheckedInAttendeeDto(a.AttendeeId, a.AttendeeName, a.AttendeeEmail)).ToList()
                ))
                .OrderByDescending(x => x.EventDate)
                .ToList();

            return Ok(grouped);
        }
    }
}