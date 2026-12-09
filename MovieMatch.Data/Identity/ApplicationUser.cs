using Microsoft.AspNetCore.Identity;
using System.ComponentModel.DataAnnotations;

namespace MovieMatch.Data.Identity;

public class ApplicationUser : IdentityUser
{
    public bool MustChangePassword { get; set; }

    [MaxLength(50)]
    public string? DisplayName { get; set; }
}
