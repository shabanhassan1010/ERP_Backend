using ErpSystem.Domain.Models.Common;

namespace ErpSystem.Domain.Models.Organisation;

// Table HR_EMPLOYEE_EXIT: one row each time a person leaves the company. Somebody who comes back keeps their old rows, so the history stays.
public class EmployeeExit : AuditableEntity
{
    public int EmployeeExitId { get; set; }
    public int EmployeeId { get; set; }
    public DateOnly LeftOn { get; set; }          // the last working day. CreatedAt says when HR recorded it
    public DateOnly? ReturnedOn { get; set; }     // null = has not come back

    public Employee Employee { get; set; } = null!;
}
