using Authentication.API.Data;
using Authentication.API.DTOs;
using Authentication.API.Entities;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using SharedLibrary.Responses;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;

namespace Authentication.API.Repositories
{
    public interface IUserRepository
    {
        Task<Response> RegisterAsync(RegisterUserDTO dto, CancellationToken cancellationToken = default);
        Task<AuthTokenDTO?> LoginAsync(LoginDTO dto, CancellationToken cancellationToken = default);
        Task<UserProfileDTO?> GetUserAsync(int userId, CancellationToken cancellationToken = default);
    }

    public class UserRepository(AuthDbContext context, IConfiguration config) : IUserRepository
    {
        private readonly PasswordHasher<AppUser> _passwordHasher = new();

        public async Task<Response> RegisterAsync(RegisterUserDTO dto, CancellationToken cancellationToken = default)
        {
            var normalizedEmail = dto.Email.Trim().ToLowerInvariant();
            var exists = await context.Users.AnyAsync(u => u.Email == normalizedEmail, cancellationToken);
            if (exists)
                return new Response("Error", $"User with email {dto.Email} already exists");

            var user = new AppUser
            {
                Name = dto.Name.Trim(),
                Email = normalizedEmail,
                Role = "User",
                DateRegistered = DateTime.UtcNow
            };
            user.PasswordHash = _passwordHasher.HashPassword(user, dto.Password);

            try
            {
                context.Users.Add(user);
                await context.SaveChangesAsync(cancellationToken);
                return new Response("Success", "User registered successfully");
            }
            catch (DbUpdateException)
            {
                return new Response("Error", $"User with email {dto.Email} already exists");
            }
        }

        public async Task<AuthTokenDTO?> LoginAsync(LoginDTO dto, CancellationToken cancellationToken = default)
        {
            var normalizedEmail = dto.Email.Trim().ToLowerInvariant();
            var user = await context.Users.AsNoTracking().FirstOrDefaultAsync(u => u.Email == normalizedEmail, cancellationToken);
            if (user is null)
                return null;

            var verification = _passwordHasher.VerifyHashedPassword(user, user.PasswordHash, dto.Password);
            if (verification == PasswordVerificationResult.Failed)
                return null;

            var token = GenerateJwtToken(user);
            return new AuthTokenDTO(user.Id, user.Email, user.Role, token);
        }

        public async Task<UserProfileDTO?> GetUserAsync(int userId, CancellationToken cancellationToken = default)
        {
            var user = await context.Users.AsNoTracking().FirstOrDefaultAsync(u => u.Id == userId, cancellationToken);
            if (user is null)
                return null;

            return new UserProfileDTO(user.Id, user.Name, user.Email, user.Role, user.DateRegistered);
        }

        private string GenerateJwtToken(AppUser user)
        {
            var jwtKey = config["JWT:Key"] ?? throw new InvalidOperationException("JWT:Key configuration is missing.");
            if (Encoding.UTF8.GetByteCount(jwtKey) < 32)
                throw new InvalidOperationException("JWT:Key must be at least 32 bytes for HS256.");

            var issuer = config["JWT:Issuer"] ?? throw new InvalidOperationException("JWT:Issuer configuration is missing.");
            var audience = config["JWT:Audience"] ?? throw new InvalidOperationException("JWT:Audience configuration is missing.");

            var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey));
            var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

            var claims = new[]
            {
                new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),
                new Claim(ClaimTypes.Name, user.Name),
                new Claim(ClaimTypes.Email, user.Email),
                new Claim(ClaimTypes.Role, user.Role)
            };

            var token = new JwtSecurityToken(
                issuer: issuer,
                audience: audience,
                claims: claims,
                expires: DateTime.UtcNow.AddHours(2),
                signingCredentials: creds);

            return new JwtSecurityTokenHandler().WriteToken(token);
        }
    }
}
