using ErpSystem.Domain.Models.Organisation;
using Microsoft.AspNetCore.Identity;

namespace ErpSystem.Domain.Identity;

// Table AspNetUsers: the login. <Guid> makes the id a Guid (uniqueidentifier). Only the login ids are Guid; every other table has an integer id.
// No IsActive here: a login is disabled with Identity's own LockoutEnd.
public class ApplicationUser : IdentityUser<Guid>
{
    // True after an admin creates the login or resets the password. The person must choose a new password first.
    public bool MustChangePassword { get; set; }

    // The person who owns this login. The link itself is the column HR_EMPLOYEE.UserId.
    public Employee? Employee { get; set; }
}
