using ErpSystem.Domain.Enums;

namespace ErpSystem.Application.Features.JobTitles.DTOs;

public class JobTitleResponse
{
    public int JobTitleId { get; set; }
    public string NameEn { get; set; } = string.Empty;
    public string? NameAr { get; set; }
    public PositionLevel PositionLevel { get; set; }   // in JSON: Owner, Manager, Supervisor or Employee
    public bool IsActive { get; set; }
}
