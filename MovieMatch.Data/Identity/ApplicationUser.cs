using Microsoft.AspNetCore.Identity;
using System.ComponentModel.DataAnnotations;

namespace MovieMatch.Data.Identity;

/// <summary>
/// Represents a MovieMatch application user.
/// Extends ASP.NET Core Identity with additional application-specific properties.
/// </summary>
public class ApplicationUser : IdentityUser
{
    /// <summary>
    /// Gets or sets whether the user must change their password
    /// before accessing the application normally.
    /// </summary>
    public bool MustChangePassword { get; set; }

    /// <summary>
    /// Gets or sets the user's optional display name.
    /// The maximum allowed length is 50 characters.
    /// </summary>
    [MaxLength(50)]
    public string? DisplayName { get; set; }
}
