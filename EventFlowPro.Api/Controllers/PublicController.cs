using EventFlowPro.Api.Data;
using EventFlowPro.Api.Models;
using EventFlowPro.Api.Services;

namespace EventFlowPro.Api.Controllers
{
    [ApiController]
    [Route("api/public")]
    public class PublicController : ControllerBase
    {
        private readonly EventFlowDbContext _db;
        private readonly IQrService _qr;
        private readonly IHubContext<Hubs.StatsHub> _hub;
        public PublicController(EventFlowDbContext db, IQrService qr, IHubContext<Hubs.StatsHub> hub)
        {
            _db = db; _qr = qr; _hub = hub;
        }

        [HttpGet("events")]
        [AllowAnonymous]
        public async Task<ActionResult<IEnumerable<EventDto>>> GetActiveEvents([FromQuery] int? categoryId)
        {
            var q = _db.Events.Include(e => e.Category).Where(e => e.IsActive);
            if (categoryId.HasValue) q = q.Where(e => e.CategoryId == categoryId);
            var list = await q.OrderBy(e => e.Date).Select(e => new EventDto(
                e.Id, e.Title, e.Description, e.Date, e.Location, e.CategoryId, e.Category!.Name, e.IsActive)).ToListAsync();
            return Ok(list);
        }

        [HttpGet("categories")]
        [AllowAnonymous]
        public async Task<ActionResult<IEnumerable<CategoryDto>>> GetCategories()
        {
            var list = await _db.Categories.OrderBy(c => c.Name)
                .Select(c => new CategoryDto(c.Id, c.Name)).ToListAsync();
            return Ok(list);
        }

        // Public self-registration -> generate personal QR for a specific event
        [HttpPost("self-register")]
        [AllowAnonymous]
        public async Task<IActionResult> SelfRegister([FromBody] SelfRegisterRequest req)
        {
            var ev = await _db.Events.FirstOrDefaultAsync(e => e.Id == req.EventId && e.IsActive);
            if (ev == null) return NotFound("Event not found or inactive");

            var email = req.Email.Trim();
            var attendee = await _db.Attendees.FirstOrDefaultAsync(a => a.Email == email);
            if (attendee == null)
            {
                attendee = new Attendee { Name = req.Name.Trim(), Email = email, Phone = req.Phone, Company = req.Company };
                _db.Attendees.Add(attendee);
                await _db.SaveChangesAsync();
            }

            var reg = await _db.Registrations.FindAsync(req.EventId, attendee.Id);
            if (reg == null)
            {
                reg = new Registration
                {
                    EventId = req.EventId,
                    AttendeeId = attendee.Id,
                    RegisteredAt = DateTime.UtcNow,
                    QrCodeValue = $"EFP:REG:{req.EventId}:{attendee.Id}:{Guid.NewGuid():N}"
                };
                _db.Registrations.Add(reg);
                await _db.SaveChangesAsync();

                _db.ActivityLogs.Add(new ActivityLog { Type = "Self-Registration", Message = $"{attendee.Name} self-registered for {ev.Title}", EventId = ev.Id, AttendeeId = attendee.Id });
                await _db.SaveChangesAsync();
                await Hubs.StatsHub.BroadcastActivityAsync(_hub, new { type = "Self-Registration", eventId = ev.Id, attendeeId = attendee.Id, at = DateTime.UtcNow });
            }

            // Generate QR (PNG default)
            var size = req.Size ?? 10;
            if (string.Equals(req.Format, "svg", StringComparison.OrdinalIgnoreCase))
            {
                var svg = _qr.GenerateSvg(reg.QrCodeValue, size);
                return Content(svg, "image/svg+xml");
            }
            else
            {
                var png = _qr.GeneratePng(reg.QrCodeValue, size);
                return File(png, "image/png");
            }
        }
    }
}