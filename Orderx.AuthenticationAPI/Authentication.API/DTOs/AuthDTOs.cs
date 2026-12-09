using System.ComponentModel.DataAnnotations;

namespace Authentication.API.DTOs
{
    public record RegisterUserDTO(
        [Required] string Name,
        [Required, EmailAddress] string Email,
        [Required, MinLength(6)] string Password,
        string? Role = "User"
    );

    public record LoginDTO(
        [Required, EmailAddress] string Email,
        [Required] string Password
    );

    public record AuthTokenDTO(
        int UserId,
        string Email,
        string Role,
        string Token
    );

    public record UserProfileDTO(
        int Id,
        string Name,
        string Email,
        string Role,
        DateTime DateRegistered
    );
}
