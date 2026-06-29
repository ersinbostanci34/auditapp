using System.ComponentModel.DataAnnotations;

namespace AuditApp.Api.Models;

public class RegisterRequest
{
    [Required]
    [EmailAddress]
    public string Email { get; set; } = null!;

    [Required]
    [MinLength(6)]
    public string Password { get; set; } = null!;

    public string? Role { get; set; }
}
