using ErpSystem.Domain.Models.Common;

namespace ErpSystem.Domain.Models.Organisation;

// Table HR_DEPARTMENT_TYPE: kind of department (support function, operations ...).
public class DepartmentType : AuditableEntity
{
    public int DepartmentTypeId { get; set; }
    public string NameEn { get; set; } = string.Empty;
    public string? NameAr { get; set; }

    public ICollection<Department> Departments { get; set; } = new List<Department>();
}
