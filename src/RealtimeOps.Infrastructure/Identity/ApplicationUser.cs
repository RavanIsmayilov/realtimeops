using Microsoft.AspNetCore.Identity;

namespace RealtimeOps.Infrastructure.Identity;

public class ApplicationUser : IdentityUser<Guid>
{
    public string DisplayName { get; set; } = string.Empty;
}
