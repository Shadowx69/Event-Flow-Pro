using EventFlowPro.Api.Data;
using EventFlowPro.Api.Models;

namespace EventFlowPro.Api.Controllers
{
    [ApiController]
    [Route("api/events")]
    [Authorize]
    public class EventsController : ControllerBase
    {
        private readonly EventFlowDbContext _db;
        public EventsController(EventFlowDbContext db) { _db = db; }

        [HttpGet]
        public async Task<ActionResult<IEnumerable<EventDto>>> Get([FromQuery] int? categoryId)
        {
            var q = _db.Events.Include(e => e.Category).AsQueryable();
            if (categoryId.HasValue) q = q.Where(e => e.CategoryId == categoryId);
            var list = await q.OrderByDescending(e => e.Date).Select(e => new EventDto(
                e.Id, e.Title, e.Description, e.Date, e.Location, e.CategoryId, e.Category!.Name, e.IsActive)).ToListAsync();
            return Ok(list);
        }

        [HttpGet("{id}")]
        public async Task<ActionResult<EventDto>> GetById(int id)
        {
            var e = await _db.Events.Include(x => x.Category).FirstOrDefaultAsync(x => x.Id == id);
            if (e == null) return NotFound();
            return new EventDto(e.Id, e.Title, e.Description, e.Date, e.Location, e.CategoryId, e.Category!.Name, e.IsActive);
        }

        [HttpPost]
        public async Task<ActionResult<EventDto>> Create([FromBody] EventCreateDto dto)
        {
            var e = new Event
            {
                Title = dto.Title,
                Description = dto.Description,
                Date = dto.Date,
                Location = dto.Location,
                CategoryId = dto.CategoryId,
                IsActive = dto.IsActive
            };
            _db.Events.Add(e);
            await _db.SaveChangesAsync();
            await _db.Entry(e).Reference(x => x.Category).LoadAsync();
            return CreatedAtAction(nameof(GetById), new { id = e.Id },
                new EventDto(e.Id, e.Title, e.Description, e.Date, e.Location, e.CategoryId, e.Category!.Name, e.IsActive));
        }

        [HttpPut("{id}")]
        public async Task<ActionResult> Update(int id, [FromBody] EventCreateDto dto)
        {
            var e = await _db.Events.FindAsync(id);
            if (e == null) return NotFound();
            e.Title = dto.Title; e.Description = dto.Description; e.Date = dto.Date; e.Location = dto.Location; e.CategoryId = dto.CategoryId; e.IsActive = dto.IsActive;
            await _db.SaveChangesAsync();
            return NoContent();
        }

        [HttpDelete("{id}")]
        public async Task<ActionResult> Delete(int id)
        {
            var e = await _db.Events.FindAsync(id);
            if (e == null) return NotFound();
            _db.Events.Remove(e);
            await _db.SaveChangesAsync();
            return NoContent();
        }
    }
}