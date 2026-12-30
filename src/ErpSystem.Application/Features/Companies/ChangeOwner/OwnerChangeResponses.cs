using ErpSystem.Application.Features.Employees.DTOs;

namespace ErpSystem.Application.Features.Companies.ChangeOwner;

// What the screen shows before the save. Nothing is changed yet.
public class OwnerChangeResponse
{
    public PossibleManagerResponse OldOwner { get; set; } = null!;   // leaves the company
    public PossibleManagerResponse NewOwner { get; set; } = null!;   // with the code and the position of today

    // The new owner takes the job title and the department of the old one.
    public string JobTitleName { get; set; } = string.Empty;
    public string DepartmentName { get; set; } = string.Empty;
    public bool GetsNewCode { get; set; }                            // true when that is another department, as in a transfer

    // The people under the new owner until now. HR says where each one goes.
    public List<ReportToMoveResponse> Reports { get; set; } = [];

    // The people under the old owner. They move to the new one by themselves.
    public List<MovedEmployeeResponse> MovedEmployees { get; set; } = [];
}

public class ChangeOwnerResponse
{
    public EmployeeResponse NewOwner { get; set; } = null!;
    public EmployeeResponse OldOwner { get; set; } = null!;
    public List<MovedEmployeeResponse> MovedEmployees { get; set; } = [];   // they have another manager now
}
