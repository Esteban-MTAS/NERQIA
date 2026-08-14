using Microsoft.AspNetCore.Identity;

namespace NERQIA.Infrastructure.Identity;

public sealed class ApplicationUser : IdentityUser
{
    public required string FirstName { get; set; }

    public required string LastName { get; set; }

    public bool IsActive { get; set; } = true;
}
