using ErpSystem.Domain.Identity;

namespace ErpSystem.Application.Interfaces.IRepository;

public interface IUserRepository
{
    Task<ApplicationUser?> FindByUserNameOrEmailAsync(string userNameOrEmail);

    // The user can be null: the check then takes the same time and answers false.
    Task<bool> CheckPasswordAsync(ApplicationUser? user, string password);

    Task RecordWrongPasswordAsync(Guid userId);
    Task ClearWrongPasswordsAsync(Guid userId);

    Task<IList<string>> GetRolesAsync(ApplicationUser user);
    Task<int?> GetEmployeeIdAsync(Guid userId, CancellationToken cancellationToken);   // null = a login without an employee
}
