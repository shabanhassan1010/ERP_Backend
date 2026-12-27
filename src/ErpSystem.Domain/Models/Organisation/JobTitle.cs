using ErpSystem.Domain.Enums;
using ErpSystem.Domain.Models.Common;

namespace ErpSystem.Domain.Models.Organisation;

// Table HR_JOB_TITLE. The title decides the position, and the position decides who a person can report to.
public class JobTitle : AuditableEntity
{
    public int JobTitleId { get; set; }
    public string NameEn { get; set; } = string.Empty;
    public string? NameAr { get; set; }
    public PositionLevel PositionLevel { get; set; }
    public bool IsActive { get; set; } = true;

    public ICollection<Employee> Employees { get; set; } = new List<Employee>();
}
