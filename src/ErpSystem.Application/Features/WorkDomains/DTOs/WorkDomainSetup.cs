namespace ErpSystem.Application.Features.WorkDomains.DTOs;

// From the repository to the checklist: what the department has already.
public record WorkDomainSetup(bool HasPeople, bool HasSetupAdmin, bool HasStatuses, bool HasPriorities, bool HasCategories);
