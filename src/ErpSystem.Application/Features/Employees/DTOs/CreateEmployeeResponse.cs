namespace ErpSystem.Application.Features.Employees.DTOs;

public class CreateEmployeeResponse
{
    public EmployeeResponse Employee { get; set; } = null!;

    // The people who now report to the new employee. The screen tells HR who moved. Empty most of the time.
    public List<MovedEmployeeResponse> MovedEmployees { get; set; } = [];
}

public class MovedEmployeeResponse
{
    public int EmployeeId { get; set; }
    public string EmployeeCode { get; set; } = string.Empty;
    public string NameEn { get; set; } = string.Empty;
}
