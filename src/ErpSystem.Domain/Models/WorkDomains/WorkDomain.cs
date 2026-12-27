using ErpSystem.Domain.Models.Collaboration;
using ErpSystem.Domain.Models.Common;
using ErpSystem.Domain.Models.Organisation;
using ErpSystem.Domain.Models.SharedService;
using ErpSystem.Domain.Models.Sla;
using ErpSystem.Domain.Models.Workflow;

namespace ErpSystem.Domain.Models.WorkDomains;

// Table WORK_DOMAIN: one row per department that offers services (IT, HR, PROC).
// Departments differ by the switches on this row, not by new tables.
public class WorkDomain : AuditableEntity
{
    public int WorkDomainId { get; set; }
    public string Code { get; set; } = string.Empty;   // IT, HR, PROC. The code refers to it, never to the name
    public string NameEn { get; set; } = string.Empty;
    public string? NameAr { get; set; }
    public int OwnerDepartmentId { get; set; }   // one domain per department
    public int CompanyId { get; set; }   // the company that provides the service
    public bool TicketsEnabled { get; set; }
    public bool TasksEnabled { get; set; }
    public bool ProjectsEnabled { get; set; }
    public bool SlaEnabled { get; set; }   // calculate SLA clocks
    public bool EvaluationEnabled { get; set; }   // the rating of the requester closes a resolved ticket
    public bool AllowSelfClaim { get; set; }   // members may take items from the queue of the team
    public bool RequireReassignReason { get; set; }
    public int? AutoCloseResolvedAfterDays { get; set; }   // working days. Null = never
    public int? CalendarId { get; set; }   // the days and hours of the department itself
    public bool IsSharedService { get; set; }   // serves several companies through SERVICE_AGREEMENT
    public bool IsActive { get; set; }   // false until the setup is complete

    public Department OwnerDepartment { get; set; } = null!;
    public Company Company { get; set; } = null!;
    public SlaCalendar? Calendar { get; set; }
    public ICollection<WorkDomainStaff> Staff { get; set; } = new List<WorkDomainStaff>();
    public ICollection<WorkflowStatus> Statuses { get; set; } = new List<WorkflowStatus>();
    public ICollection<DomainPriority> Priorities { get; set; } = new List<DomainPriority>();
    public ICollection<WorkCategory> Categories { get; set; } = new List<WorkCategory>();
    public ICollection<TicketType> TicketTypes { get; set; } = new List<TicketType>();
    public ICollection<ProjectType> ProjectTypes { get; set; } = new List<ProjectType>();
    public ICollection<ReasonList> ReasonLists { get; set; } = new List<ReasonList>();
    public ICollection<NotificationRule> NotificationRules { get; set; } = new List<NotificationRule>();
    public ICollection<SlaPolicy> SlaPolicies { get; set; } = new List<SlaPolicy>();
    public ICollection<ServiceAgreement> Agreements { get; set; } = new List<ServiceAgreement>();
}
