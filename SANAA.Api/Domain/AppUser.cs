using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Identity;

namespace SANAA.Api.Domain;

public sealed class AppUser : IdentityUser<Guid>
{
    [MaxLength(120)]
    public required string DisplayName { get; set; }

    public bool IsActive { get; set; } = true;

    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
}
