using ErpSystem.Domain.Models.Common;
using ErpSystem.Domain.Models.Sla;
using ErpSystem.Domain.Models.Teams;
using ErpSystem.Domain.Models.WorkDomains;
using ErpSystem.Domain.Models.Workflow;

namespace ErpSystem.Domain.Models.SharedService;

// Table SERVICE_AGREEMENT_RULE: for one category of the agreement: another team, another SLA policy, or both.
public class ServiceAgreementRule : AuditableEntity
{
    public int AgreementRuleId { get; set; }
    public int AgreementId { get; set; }
    public int WorkDomainId { get; set; }   // same as in the agreement. The database keeps them equal
    public int CategoryId { get; set; }
    public int? DefaultTeamId { get; set; }
    public int? SlaPolicyId { get; set; }

    public ServiceAgreement Agreement { get; set; } = null!;
    public WorkDomain WorkDomain { get; set; } = null!;
    public WorkCategory Category { get; set; } = null!;
    public Team? DefaultTeam { get; set; }
    public SlaPolicy? SlaPolicy { get; set; }
}
