#region
using System.Reflection;
using ErpSystem.Domain.Identity;
using Microsoft.AspNetCore.Identity;
#endregion

namespace ErpSystem.Infrastructure.Security;

// The password rules that Identity does not have. Length, capital letter and number are in ModuleInfrastructureDependencies.
// Identity runs this class by itself every time a password is chosen.
public class CommonPasswordValidator : IPasswordValidator<ApplicationUser>
{
    private const int MaxLength = 128;

    // static = the file is read once, not for every password.
    private static readonly HashSet<string> CommonPasswords = LoadCommonPasswords();

    public Task<IdentityResult> ValidateAsync(UserManager<ApplicationUser> manager, ApplicationUser user, string? password)
    {
        var errors = new List<IdentityError>();
        var value = password ?? string.Empty;

        if (value.Length > MaxLength)
            errors.Add(new IdentityError { Code = "PasswordTooLong", Description = $"Passwords can't be longer than {MaxLength} characters." });

        // The list has small letters only, so Password1 and PASSWORD1 are both found.
        if (CommonPasswords.Contains(value.ToLowerInvariant()))
            errors.Add(new IdentityError { Code = "PasswordTooCommon", Description = "This password is too common. Choose another one." });

        if (!string.IsNullOrEmpty(user.UserName) && value.Contains(user.UserName, StringComparison.OrdinalIgnoreCase))
            errors.Add(new IdentityError { Code = "PasswordContainsUserName", Description = "The password can't contain the user name." });

        var result = errors.Count == 0 ? IdentityResult.Success : IdentityResult.Failed(errors.ToArray());
        return Task.FromResult(result);
    }

    #region Private Methods
    // CommonPasswords.txt is inside the dll (EmbeddedResource), so it can't be forgotten when we publish.
    private static HashSet<string> LoadCommonPasswords()
    {
        using var stream = Assembly.GetExecutingAssembly().GetManifestResourceStream("ErpSystem.Infrastructure.Security.CommonPasswords.txt")
            ?? throw new InvalidOperationException("CommonPasswords.txt is missing from the project.");
        using var reader = new StreamReader(stream);

        var passwords = new HashSet<string>();
        while (reader.ReadLine() is { } line)
            passwords.Add(line.Trim());

        return passwords;
    }
    #endregion
}
