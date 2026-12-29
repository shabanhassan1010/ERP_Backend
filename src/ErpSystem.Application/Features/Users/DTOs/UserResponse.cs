using System.Text.Json.Serialization;

namespace ErpSystem.Application.Features.Users.DTOs;

public class UserResponse
{
    public Guid Id { get; set; }
    public string UserName { get; set; } = string.Empty;
    public string? Email { get; set; }
    public List<string> Roles { get; set; } = [];
    public LoginStatus Status { get; set; }
    public bool MustChangePassword { get; set; }   // true = has not chosen a password of their own yet

    // null = a login without an employee record
    public int? EmployeeId { get; set; }
    public string? EmployeeCode { get; set; }
    public string? EmployeeName { get; set; }
}

[JsonConverter(typeof(JsonStringEnumConverter<LoginStatus>))]   // JSON says "Active", not 0
public enum LoginStatus
{
    Active,
    Locked,     // 5 wrong passwords: opens by itself after 5 minutes
    Disabled    // an admin stopped it
}
