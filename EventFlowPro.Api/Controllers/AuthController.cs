using EventFlowPro.Api.Models;
using EventFlowPro.Api.Services;

namespace EventFlowPro.Api.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class AuthController : ControllerBase
    {
        private readonly IAuthService _auth;
        public AuthController(IAuthService auth)
        {
            _auth = auth;
        }

        [HttpPost("login")]
        [AllowAnonymous]
        public async Task<ActionResult<LoginResponse>> Login([FromBody] LoginRequest req)
        {
            var token = await _auth.LoginAsync(req.Email, req.Password);
            if (token == null) return Unauthorized();
            return Ok(new LoginResponse(token, "Admin", req.Email));
        }
    }
}