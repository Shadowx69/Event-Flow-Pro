using EventFlowPro.Api.Data;
using EventFlowPro.Api.Models;

namespace EventFlowPro.Api.Controllers
{
    [ApiController]
    [Route("api/categories")]
    [Authorize]
    public class CategoriesController : ControllerBase
    {
        private readonly EventFlowDbContext _db;
        public CategoriesController(EventFlowDbContext db) { _db = db; }

        [HttpGet]
        public async Task<ActionResult<IEnumerable<CategoryDto>>> Get()
        {
            var list = await _db.Categories.OrderBy(c => c.Name)
                .Select(c => new CategoryDto(c.Id, c.Name)).ToListAsync();
            return Ok(list);
        }

        [HttpPost]
        public async Task<ActionResult<CategoryDto>> Create([FromBody] CategoryCreateDto dto)
        {
            var exists = await _db.Categories.AnyAsync(c => c.Name == dto.Name);
            if (exists) return Conflict("Category exists");
            var c = new EventCategory { Name = dto.Name };
            _db.Categories.Add(c);
            await _db.SaveChangesAsync();
            return CreatedAtAction(nameof(Get), new { id = c.Id }, new CategoryDto(c.Id, c.Name));
        }

        [HttpPut("{id}")]
        public async Task<ActionResult> Update(int id, [FromBody] CategoryCreateDto dto)
        {
            var c = await _db.Categories.FindAsync(id);
            if (c == null) return NotFound();
            c.Name = dto.Name;
            await _db.SaveChangesAsync();
            return NoContent();
        }

        [HttpDelete("{id}")]
        public async Task<ActionResult> Delete(int id)
        {
            var c = await _db.Categories.FindAsync(id);
            if (c == null) return NotFound();
            _db.Categories.Remove(c);
            await _db.SaveChangesAsync();
            return NoContent();
        }
    }
}