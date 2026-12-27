namespace ErpSystem.Domain.Enums;

// Roles in WORK_DOMAIN_STAFF. Admin sets up statuses, categories, SLA and agreements.
public enum WorkDomainRole : byte
{
    Triage = 1,
    Admin = 2,
    Viewer = 3
}
