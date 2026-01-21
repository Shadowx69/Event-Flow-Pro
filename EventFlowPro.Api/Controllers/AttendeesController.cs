using EventFlowPro.Api.Data;
using EventFlowPro.Api.Models;

namespace EventFlowPro.Api.Controllers
{
    [ApiController]
    [Route("api/attendees")]
    [Authorize]
    public class AttendeesController : ControllerBase
    {
        private readonly EventFlowDbContext _db;
        private readonly ICsvService _csv;
        private readonly IAttendeeService _attendeeService;
        private readonly ILogger<AttendeesController> _logger;
        public AttendeesController(EventFlowDbContext db, ICsvService csv, IAttendeeService attendeeService, ILogger<AttendeesController> logger)
        {
            _db = db; _csv = csv; _attendeeService = attendeeService; _logger = logger;
        }

        [HttpGet]
        public async Task<ActionResult<IEnumerable<AttendeeDto>>> Get([FromQuery] string? q)
        {
            var query = _db.Attendees.AsQueryable();
            if (!string.IsNullOrWhiteSpace(q))
            {
                q = q.ToLower();
                query = query.Where(a => a.Name.ToLower().Contains(q) || a.Email.ToLower().Contains(q));
            }
            var list = await query.OrderBy(a => a.Name)
                .Select(a => new AttendeeDto(a.Id, a.Name, a.Email, a.Phone, a.Company)).ToListAsync();
            return Ok(list);
        }

        [HttpPost]
        public async Task<ActionResult<AttendeeDto>> Create([FromBody] AttendeeCreateDto dto)
        {
            if (await _db.Attendees.AnyAsync(a => a.Email == dto.Email)) return Conflict(new { error = "Email exists" });
            var a = new Attendee { Name = dto.Name, Email = dto.Email, Phone = dto.Phone, Company = dto.Company };
            _db.Attendees.Add(a);
            await _db.SaveChangesAsync();
            return CreatedAtAction(nameof(Get), new { id = a.Id }, new AttendeeDto(a.Id, a.Name, a.Email, a.Phone, a.Company));
        }

        [HttpPut("{id}")]
        public async Task<ActionResult> Update(int id, [FromBody] AttendeeCreateDto dto)
        {
            var a = await _db.Attendees.FindAsync(id);
            if (a == null) return NotFound(new { error = "Attendee not found" });
            if (a.Email != dto.Email && await _db.Attendees.AnyAsync(x => x.Email == dto.Email)) return Conflict(new { error = "Email exists" });
            a.Name = dto.Name; a.Email = dto.Email; a.Phone = dto.Phone; a.Company = dto.Company;
            await _db.SaveChangesAsync();
            return NoContent();
        }

        [HttpDelete("{id}")]
        public async Task<ActionResult> Delete(int id)
        {
            var a = await _db.Attendees.FindAsync(id);
            if (a == null) return NotFound(new { error = "Attendee not found" });
            _db.Attendees.Remove(a);
            await _db.SaveChangesAsync();
            return NoContent();
        }

        [HttpPost("import")]
        [RequestSizeLimit(10_000_000)]
        public async Task<ActionResult<CsvImportSummary>> Import([FromForm] IFormFile file)
        {
            if (file == null || file.Length == 0) return BadRequest(new { error = "No file" });
            int inserted = 0, skipped = 0;
            await using var stream = file.OpenReadStream();
            var items = await _csv.ImportAttendeesAsync(stream);
            foreach (var item in items)
            {
                if (await _db.Attendees.AnyAsync(a => a.Email == item.Email)) { skipped++; continue; }
                _db.Attendees.Add(item);
                inserted++;
            }
            await _db.SaveChangesAsync();
            return Ok(new CsvImportSummary(inserted, skipped));
        }

        [HttpGet("export")]
        public async Task<IActionResult> Export()
        {
            var attendees = await _db.Attendees.AsNoTracking().ToListAsync();
            var bytes = await _csv.ExportAttendeesAsync(attendees);
            return File(bytes, "text/csv", "attendees.csv");
        }

        // POST /api/attendees/{id}/checkout
        [HttpPost("{id}/checkout")]
        [Authorize(Roles = "Staff")]
        public async Task<ActionResult<AttendeeStatusDto>> Checkout(int id, [FromQuery] int? eventId = null)
        {
            var user = User?.Identity?.Name ?? "unknown";
            _logger.LogInformation("Checkout request: attendeeId={AttendeeId}, eventId={EventId}, user={User}", id, eventId, user);
            try
            {
                var dto = await _attendeeService.CheckoutAsync(id, user, eventId);
                return Ok(dto);
            }
            catch (KeyNotFoundException ex)
            {
                _logger.LogWarning(ex, "Checkout NotFound for attendeeId={AttendeeId}", id);
                return NotFound(new { error = ex.Message });
            }
            catch (ConcurrencyException ex)
            {
                _logger.LogWarning(ex, "Checkout concurrency conflict for attendeeId={AttendeeId}", id);
                return Conflict(new { error = ex.Message });
            }
            catch (InvalidOperationException ex)
            {
                _logger.LogWarning(ex, "Checkout invalid op for attendeeId={AttendeeId}", id);
                return BadRequest(new { error = ex.Message });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Checkout server error for attendeeId={AttendeeId}", id);
                return StatusCode(500, new { error = "Server error" });
            }
        }
    }
}