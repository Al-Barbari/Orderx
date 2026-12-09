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
        Task<Response> RegisterAsync(RegisterUserDTO dto);
        Task<AuthTokenDTO?> LoginAsync(LoginDTO dto);
        Task<UserProfileDTO?> GetUserAsync(int userId);
    }

    public class UserRepository(AuthDbContext context, IConfiguration config) : IUserRepository
    {
        private readonly PasswordHasher<AppUser> _passwordHasher = new();

        public async Task<Response> RegisterAsync(RegisterUserDTO dto)
        {
            var normalizedEmail = dto.Email.Trim().ToLowerInvariant();
            var exists = await context.Users.AnyAsync(u => u.Email.ToLower() == normalizedEmail);
            if (exists)
                return new Response("Error", $"User with email {dto.Email} already exists");

            var role = string.IsNullOrWhiteSpace(dto.Role) ? "User" : dto.Role.Trim();
            var user = new AppUser
            {
                Name = dto.Name.Trim(),
                Email = normalizedEmail,
                Role = role,
                DateRegistered = DateTime.UtcNow
            };
            user.PasswordHash = _passwordHasher.HashPassword(user, dto.Password);

            context.Users.Add(user);
            await context.SaveChangesAsync();

            return new Response("Success", "User registered successfully");
        }

        public async Task<AuthTokenDTO?> LoginAsync(LoginDTO dto)
        {
            var normalizedEmail = dto.Email.Trim().ToLowerInvariant();
            var user = await context.Users.AsNoTracking().FirstOrDefaultAsync(u => u.Email.ToLower() == normalizedEmail);
            if (user is null)
                return null;

            var verification = _passwordHasher.VerifyHashedPassword(user, user.PasswordHash, dto.Password);
            if (verification == PasswordVerificationResult.Failed)
                return null;

            var token = GenerateJwtToken(user);
            return new AuthTokenDTO(user.Id, user.Email, user.Role, token);
        }

        public async Task<UserProfileDTO?> GetUserAsync(int userId)
        {
            var user = await context.Users.AsNoTracking().FirstOrDefaultAsync(u => u.Id == userId);
            if (user is null)
                return null;

            return new UserProfileDTO(user.Id, user.Name, user.Email, user.Role, user.DateRegistered);
        }

        private string GenerateJwtToken(AppUser user)
        {
            var jwtKey = config["JWT:Key"] ?? throw new InvalidOperationException("JWT:Key configuration is missing.");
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
