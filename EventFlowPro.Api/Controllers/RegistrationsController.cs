using EventFlowPro.Api.Data;
using EventFlowPro.Api.Models;

namespace EventFlowPro.Api.Controllers
{
    [ApiController]
    [Route("api/registrations")]
    [Authorize]
    public class RegistrationsController : ControllerBase
    {
        private readonly EventFlowDbContext _db;
        private readonly IQrService _qr;
        private readonly IHubContext<Hubs.StatsHub> _hub;
        public RegistrationsController(EventFlowDbContext db, IQrService qr, IHubContext<Hubs.StatsHub> hub)
        { _db = db; _qr = qr; _hub = hub; }

        [HttpGet]
        public async Task<ActionResult<IEnumerable<RegistrationDto>>> Get([FromQuery] int? eventId)
        {
            var q = _db.Registrations.Include(r => r.Event).Include(r => r.Attendee).AsQueryable();
            if (eventId.HasValue) q = q.Where(r => r.EventId == eventId);
            var list = await q.OrderByDescending(r => r.RegisteredAt)
                .Select(r => new RegistrationDto(r.EventId, r.AttendeeId, r.Event!.Title, r.Attendee!.Name, r.RegisteredAt, r.QrCodeValue))
                .ToListAsync();
            return Ok(list);
        }

        [HttpPost]
        public async Task<ActionResult<RegistrationDto>> Create([FromBody] RegistrationCreateDto dto)
        {
            if (!await _db.Events.AnyAsync(e => e.Id == dto.EventId)) return NotFound("Event not found");
            if (!await _db.Attendees.AnyAsync(a => a.Id == dto.AttendeeId)) return NotFound("Attendee not found");
            if (await _db.Registrations.AnyAsync(r => r.EventId == dto.EventId && r.AttendeeId == dto.AttendeeId)) return Conflict("Already registered");

            var reg = new Registration
            {
                EventId = dto.EventId,
                AttendeeId = dto.AttendeeId,
                RegisteredAt = DateTime.UtcNow,
                QrCodeValue = $"EFP:REG:{dto.EventId}:{dto.AttendeeId}:{Guid.NewGuid():N}"
            };
            _db.Registrations.Add(reg);
            await _db.SaveChangesAsync();
            await _db.Entry(reg).Reference(r => r.Event).LoadAsync();
            await _db.Entry(reg).Reference(r => r.Attendee).LoadAsync();

            _db.ActivityLogs.Add(new ActivityLog { Type = "Registration", Message = $"Registered {reg.Attendee!.Name} to {reg.Event!.Title}", EventId = reg.EventId, AttendeeId = reg.AttendeeId });
            await _db.SaveChangesAsync();

            await Hubs.StatsHub.BroadcastActivityAsync(_hub, new { type = "Registration", eventId = reg.EventId, attendeeId = reg.AttendeeId, at = DateTime.UtcNow });

            return CreatedAtAction(nameof(Get), new { eventId = reg.EventId },
                new RegistrationDto(reg.EventId, reg.AttendeeId, reg.Event!.Title, reg.Attendee!.Name, reg.RegisteredAt, reg.QrCodeValue));
        }

        [HttpGet("{eventId}/{attendeeId}/qr/png")]
        public async Task<IActionResult> GetQrPng(int eventId, int attendeeId, [FromQuery] int size = 10)
        {
            var reg = await _db.Registrations.FindAsync(eventId, attendeeId);
            if (reg == null) return NotFound();
            var bytes = _qr.GeneratePng(reg.QrCodeValue, size);
            return File(bytes, "image/png");
        }

        [HttpGet("batch/qr/{eventId}")]
        public async Task<IActionResult> BatchQrZip(int eventId, [FromQuery] int size = 10)
        {
            var regs = await _db.Registrations.Include(r => r.Attendee).Where(r => r.EventId == eventId).ToListAsync();
            if (!regs.Any()) return NotFound("No registrations");
            await using var ms = new MemoryStream();
            using (var zip = new System.IO.Compression.ZipArchive(ms, System.IO.Compression.ZipArchiveMode.Create, true))
            {
                foreach (var r in regs)
                {
                    var entry = zip.CreateEntry($"{r.Attendee!.Name.Replace(' ', '_')}_{r.AttendeeId}.png");
                    await using var zs = entry.Open();
                    var bytes = _qr.GeneratePng(r.QrCodeValue, size);
                    await zs.WriteAsync(bytes, 0, bytes.Length);
                }
            }
            ms.Position = 0;
            return File(ms.ToArray(), "application/zip", $"event_{eventId}_qrs.zip");
        }

        [HttpDelete]
        public async Task<IActionResult> Delete([FromQuery] int eventId, [FromQuery] int attendeeId)
        {
            var reg = await _db.Registrations.FindAsync(eventId, attendeeId);
            if (reg == null) return NotFound();
            _db.Registrations.Remove(reg);
            await _db.SaveChangesAsync();
            _db.ActivityLogs.Add(new ActivityLog { Type = "Registration-Removed", Message = $"Removed registration {attendeeId} from event {eventId}", EventId = eventId, AttendeeId = attendeeId });
            await _db.SaveChangesAsync();
            return NoContent();
        }
    }
}