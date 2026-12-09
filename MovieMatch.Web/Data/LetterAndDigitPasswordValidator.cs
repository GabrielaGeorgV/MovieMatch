using Microsoft.AspNetCore.Identity;

namespace MovieMatch.Web.Data;

public class LetterAndDigitPasswordValidator
    : IPasswordValidator<MovieMatch.Data.Identity.ApplicationUser>
{
    public Task<IdentityResult> ValidateAsync(
        UserManager<MovieMatch.Data.Identity.ApplicationUser> manager,
        MovieMatch.Data.Identity.ApplicationUser user,
        string? password)
    {
        if (string.IsNullOrEmpty(password))
        {
            return Task.FromResult(IdentityResult.Success);
        }

        var errors = new List<IdentityError>();

        if (!password.Any(char.IsLetter))
        {
            errors.Add(new IdentityError
            {
                Code = "PasswordRequiresLetter",
                Description = "Password must contain at least one letter."
            });
        }

        if (!password.Any(char.IsDigit))
        {
            errors.Add(new IdentityError
            {
                Code = "PasswordRequiresDigit",
                Description = "Password must contain at least one digit."
            });
        }

        return Task.FromResult(
            errors.Count == 0
                ? IdentityResult.Success
                : IdentityResult.Failed(errors.ToArray()));
    }
}
