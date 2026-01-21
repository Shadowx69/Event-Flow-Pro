using EventFlowPro.Api.Data;
using EventFlowPro.Api.Models;
using Microsoft.Extensions.Options;
using System.IdentityModel.Tokens.Jwt;
using Microsoft.IdentityModel.Tokens;
using System.Security.Claims;

namespace EventFlowPro.Api.Services
{
    public interface IAuthService
    {
        Task<string?> LoginAsync(string email, string password);
    }

    public class AuthService : IAuthService
    {
        private readonly EventFlowDbContext _db;
        private readonly IConfiguration _config;

        public AuthService(EventFlowDbContext db, IConfiguration config)
        {
            _db = db;
            _config = config;
        }

        public async Task<string?> LoginAsync(string email, string password)
        {
            var admin = await _db.Admins.AsNoTracking().FirstOrDefaultAsync(a => a.Email == email);
            if (admin == null || admin.Password != password) return null;

            var jwt = _config.GetSection("Jwt");
            var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwt["Key"]!));
            var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

            var claims = new List<Claim>
            {
                new Claim(JwtRegisteredClaimNames.Sub, admin.Email),
                new Claim(ClaimTypes.Name, admin.Name),
                new Claim(ClaimTypes.NameIdentifier, admin.Id.ToString()),
                new Claim(ClaimTypes.Role, "Staff") // grant Staff role
            };

            var token = new JwtSecurityToken(
                issuer: jwt["Issuer"],
                audience: jwt["Audience"],
                claims: claims,
                expires: DateTime.UtcNow.AddMinutes(jwt.GetValue<int>("ExpiresMinutes")),
                signingCredentials: creds
            );

            return new JwtSecurityTokenHandler().WriteToken(token);
        }
    }
}