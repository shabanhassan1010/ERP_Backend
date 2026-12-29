namespace ErpSystem.Application.Features.Companies.DTOs;

// What is still active inside a company. All must be 0 before it can be deactivated.
public record CompanyUses(int SubCompanies, int Branches, int Departments, int Employees);
