using ErpSystem.Domain.Enums;
using ErpSystem.Domain.Models.Common;

namespace ErpSystem.Domain.Models.Teams;

// Table LKP_TEAM_ROLE: fixed list, the same in every database.
public class TeamRole : AuditableEntity
{
    public TeamRoleCode TeamRoleId { get; set; }
    public string Code { get; set; } = string.Empty;   // MEMBER, KEY_PERSON
    public string NameEn { get; set; } = string.Empty;
}
