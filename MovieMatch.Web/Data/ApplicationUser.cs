using Microsoft.AspNetCore.Identity;

namespace MovieMatch.Web.Data;

public class ApplicationUser : IdentityUser
{
    public bool MustChangePassword { get; set; } = false;
}
