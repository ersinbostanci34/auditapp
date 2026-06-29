using System.ComponentModel.DataAnnotations;

namespace AuditApp.Api.Models;

public class AssignRoleRequest
{
    [Required]
    public string Email { get; set; } = null!;

    [Required]
    public string Role { get; set; } = null!;
}
