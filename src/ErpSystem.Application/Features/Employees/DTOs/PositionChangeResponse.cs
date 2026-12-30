using ErpSystem.Domain.Enums;

namespace ErpSystem.Application.Features.Employees.DTOs;

// What the screen shows before a promotion or a transfer is saved. Nothing is changed yet.
public class PositionChangeResponse
{
    public PositionLevel NewPositionLevel { get; set; }

    // Who the person can report to in the new position. One name: it is taken by itself.
    public List<PossibleManagerResponse> PossibleManagers { get; set; } = [];

    // The people under this person now. HR says where each one goes.
    public List<ReportToMoveResponse> Reports { get; set; } = [];

    // They report to somebody higher only because this position was empty, so they move to this person by themselves.
    public List<MovedEmployeeResponse> WaitingEmployees { get; set; } = [];
}

public class ReportToMoveResponse
{
    public int EmployeeId { get; set; }
    public string EmployeeCode { get; set; } = string.Empty;
    public string NameEn { get; set; } = string.Empty;
    public List<PossibleManagerResponse> PossibleManagers { get; set; } = [];
}

public class ChangePositionResponse
{
    public EmployeeResponse Employee { get; set; } = null!;

    // Everybody who has another manager now, without the person themselves.
    public List<MovedEmployeeResponse> MovedEmployees { get; set; } = [];
}
