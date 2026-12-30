#region
using ErpSystem.Domain.Identity;
using ErpSystem.Domain.Models.Collaboration;
using ErpSystem.Domain.Models.Organisation;
using ErpSystem.Domain.Models.SharedService;
using ErpSystem.Domain.Models.Sla;
using ErpSystem.Domain.Models.Teams;
using ErpSystem.Domain.Models.WorkDomains;
using ErpSystem.Domain.Models.WorkItems;
using ErpSystem.Domain.Models.Workflow;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
#endregion

namespace ErpSystem.Infrastructure.DBContext;

// IdentityDbContext brings the AspNet... tables. <user, role, Guid> = the id of the user and of the role is a Guid.
public class ErpSystemDbContext : IdentityDbContext<ApplicationUser, IdentityRole<Guid>, Guid>
{
    #region Constructor
    public ErpSystemDbContext(DbContextOptions<ErpSystemDbContext> options)
        : base(options)
    {
    }
    #endregion

    public DbSet<RefreshToken> RefreshTokens { get; set; }

    #region Organisation
    public DbSet<Company> Companies { get; set; }
    public DbSet<Branch> Branches { get; set; }
    public DbSet<DepartmentType> DepartmentTypes { get; set; }
    public DbSet<Department> Departments { get; set; }
    public DbSet<JobTitle> JobTitles { get; set; }
    public DbSet<Employee> Employees { get; set; }
    public DbSet<DepartmentRole> DepartmentRoles { get; set; }
    public DbSet<EmployeeExit> EmployeeExits { get; set; }
    public DbSet<EmployeeTransfer> EmployeeTransfers { get; set; }
    #endregion

    #region WorkDomains
    public DbSet<WorkDomain> WorkDomains { get; set; }
    public DbSet<WorkDomainStaff> WorkDomainStaff { get; set; }
    public DbSet<NumberSequence> NumberSequences { get; set; }
    #endregion

    #region Teams
    public DbSet<Team> Teams { get; set; }
    public DbSet<TeamRole> TeamRoles { get; set; }
    public DbSet<TeamMember> TeamMembers { get; set; }
    public DbSet<TeamEvent> TeamEvents { get; set; }
    #endregion

    #region WorkItems
    public DbSet<WorkItem> WorkItems { get; set; }
    public DbSet<Ticket> Tickets { get; set; }
    public DbSet<WorkTask> Tasks { get; set; }
    public DbSet<Project> Projects { get; set; }
    public DbSet<ProjectParticipant> ProjectParticipants { get; set; }
    public DbSet<ProjectMember> ProjectMembers { get; set; }
    public DbSet<TaskDependency> TaskDependencies { get; set; }
    public DbSet<WorkItemLink> WorkItemLinks { get; set; }
    public DbSet<WorkItemAssignment> WorkItemAssignments { get; set; }
    public DbSet<WorkItemStatusHistory> WorkItemStatusHistory { get; set; }
    public DbSet<WorkItemEvent> WorkItemEvents { get; set; }
    #endregion

    #region Collaboration
    public DbSet<WorkItemComment> WorkItemComments { get; set; }
    public DbSet<WorkItemWorkDone> WorkItemWorkDone { get; set; }
    public DbSet<WorkItemAttachment> WorkItemAttachments { get; set; }
    public DbSet<Document> Documents { get; set; }
    public DbSet<WorkItemWatcher> WorkItemWatchers { get; set; }
    public DbSet<OutboxMessage> OutboxMessages { get; set; }
    public DbSet<UserNotification> UserNotifications { get; set; }
    public DbSet<NotificationRule> NotificationRules { get; set; }
    #endregion

    #region Workflow
    public DbSet<StatusCategory> StatusCategories { get; set; }
    public DbSet<WorkflowStatus> WorkflowStatuses { get; set; }
    public DbSet<WorkflowTransition> WorkflowTransitions { get; set; }
    public DbSet<PriorityLevel> PriorityLevels { get; set; }
    public DbSet<DomainPriority> DomainPriorities { get; set; }
    public DbSet<WorkCategory> WorkCategories { get; set; }
    public DbSet<TicketType> TicketTypes { get; set; }
    public DbSet<ProjectType> ProjectTypes { get; set; }
    public DbSet<ReasonList> ReasonLists { get; set; }
    public DbSet<ReasonItem> ReasonItems { get; set; }
    #endregion

    #region Sla
    public DbSet<SlaCalendar> SlaCalendars { get; set; }
    public DbSet<SlaCalendarHoliday> SlaCalendarHolidays { get; set; }
    public DbSet<SlaPolicy> SlaPolicies { get; set; }
    public DbSet<SlaTarget> SlaTargets { get; set; }
    public DbSet<TicketSla> TicketSlas { get; set; }
    public DbSet<TicketEvaluation> TicketEvaluations { get; set; }
    public DbSet<ApprovalRequest> ApprovalRequests { get; set; }
    #endregion

    #region SharedService
    public DbSet<ServiceRecipient> ServiceRecipients { get; set; }
    public DbSet<ServiceAgreement> ServiceAgreements { get; set; }
    public DbSet<ServiceAgreementRule> ServiceAgreementRules { get; set; }
    #endregion

    // For every DateTime column of every table. It changes how we read, not the tables, so it needs no migration.
    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
    {
        configurationBuilder.Properties<DateTime>().HaveConversion<UtcDateTimeConverter>();
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        // First, so that our configurations can change what Identity sets.
        base.OnModelCreating(modelBuilder);

        // Finds every IEntityTypeConfiguration class in this project, so a new table needs no line here.
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(ErpSystemDbContext).Assembly);
    }
}