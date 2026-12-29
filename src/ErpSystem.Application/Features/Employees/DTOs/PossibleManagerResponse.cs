using ErpSystem.Domain.Enums;

namespace ErpSystem.Application.Features.Employees.DTOs;

// One person that a new employee can report to.
public class PossibleManagerResponse
{
    public int EmployeeId { get; set; }
    public string EmployeeCode { get; set; } = string.Empty;
    public string NameEn { get; set; } = string.Empty;
    public PositionLevel PositionLevel { get; set; }
}
