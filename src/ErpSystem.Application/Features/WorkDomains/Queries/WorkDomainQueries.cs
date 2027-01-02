using ErpSystem.Application.Features.WorkDomains.DTOs;
using MediatR;

namespace ErpSystem.Application.Features.WorkDomains.Queries;

// No pages: there is at most one row for each department.
public record GetWorkDomainsQuery : IRequest<List<WorkDomainResponse>>;

public record GetWorkDomainQuery(int Id) : IRequest<WorkDomainDetailsResponse>;

// Who can be named? The active employees of the department.
public record GetPossibleStaffQuery(int WorkDomainId) : IRequest<List<PossibleStaffResponse>>;
