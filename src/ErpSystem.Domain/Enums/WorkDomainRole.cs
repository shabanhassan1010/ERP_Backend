using System.Text.Json.Serialization;

namespace ErpSystem.Domain.Enums;

// Roles in WORK_DOMAIN_STAFF. Admin sets up statuses, categories, SLA and agreements.
[JsonConverter(typeof(JsonStringEnumConverter<WorkDomainRole>))]   // JSON says "Triage", not 1
public enum WorkDomainRole : byte
{
    Triage = 1,
    Admin = 2,
    Viewer = 3
}
