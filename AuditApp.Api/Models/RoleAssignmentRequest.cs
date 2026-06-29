using System.ComponentModel.DataAnnotations;

namespace AuditApp.Api.Models;

public class RoleAssignmentRequest
{
    [Required]
    [EmailAddress]
    public string Email { get; set; } = null!;

    [Required]
    public string Role { get; set; } = null!;
}
