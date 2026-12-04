using Microsoft.AspNetCore.Identity;

namespace MovieMatch.Data.Identity;

public class ApplicationUser : IdentityUser
{
    public bool MustChangePassword { get; set; }
}

