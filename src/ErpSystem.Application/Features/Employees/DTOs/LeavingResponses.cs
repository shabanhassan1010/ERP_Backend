using ErpSystem.Domain.Enums;

namespace ErpSystem.Application.Features.Employees.DTOs;

// Before HR records that somebody leaves. Nothing is changed yet.
public class LeavingResponse
{
    // The people under this person now. HR says where each one goes.
    public List<ReportToMoveResponse> Reports { get; set; } = [];
}

// Before HR records that somebody came back. Nothing is changed yet.
public class ReturningResponse
{
    public DateOnly? LeftOn { get; set; }
    public PositionLevel PositionLevel { get; set; }
    public List<PossibleManagerResponse> PossibleManagers { get; set; } = [];

    // They report to somebody higher only because this position was empty, so they move to this person by themselves.
    public List<MovedEmployeeResponse> WaitingEmployees { get; set; } = [];
}

// After leaving, coming back, or moving to another department.
public class EmployeeStatusResponse
{
    public EmployeeResponse Employee { get; set; } = null!;

    // Everybody who has another manager now, without the person themselves.
    public List<MovedEmployeeResponse> MovedEmployees { get; set; } = [];
}
