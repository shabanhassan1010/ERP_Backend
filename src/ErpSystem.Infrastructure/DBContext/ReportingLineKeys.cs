using Microsoft.EntityFrameworkCore.Migrations;

namespace ErpSystem.Infrastructure.DBContext;

// Three foreign keys of HR_EMPLOYEE that use two columns each. They protect the reporting line.
//
// They are not in EmployeeConfiguration, because EF Core would then treat PositionLevel and CompanyId
// as key columns and refuse to change them, so nobody could be promoted.
//
// How to use: call it once, as the last line of Up() in the migration that creates HR_EMPLOYEE:
//     migrationBuilder.AddReportingLineKeys();
// Down() needs nothing: dropping the table drops its keys.
public static class ReportingLineKeys
{
    public static void AddReportingLineKeys(this MigrationBuilder migrationBuilder)
    {
        // 1. The position of an employee is the position of their job title.
        migrationBuilder.AddForeignKey(
            name: "FK_HR_EMPLOYEE_JobTitle_PositionLevel",
            table: "HR_EMPLOYEE",
            columns: new[] { "JobTitleId", "PositionLevel" },
            principalTable: "HR_JOB_TITLE",
            principalColumns: new[] { "JobTitleId", "PositionLevel" });

        // 2. ManagerLevel is really the position of the person they report to.
        migrationBuilder.AddForeignKey(
            name: "FK_HR_EMPLOYEE_Manager_ManagerLevel",
            table: "HR_EMPLOYEE",
            columns: new[] { "ManagerEmployeeId", "ManagerLevel" },
            principalTable: "HR_EMPLOYEE",
            principalColumns: new[] { "EmployeeId", "PositionLevel" });

        // 3. A manager reports to someone in the same company, and that can only be its owner.
        migrationBuilder.AddForeignKey(
            name: "FK_HR_EMPLOYEE_Manager_SameCompany",
            table: "HR_EMPLOYEE",
            columns: new[] { "ManagerEmployeeId", "OwnerCompanyId" },
            principalTable: "HR_EMPLOYEE",
            principalColumns: new[] { "EmployeeId", "CompanyId" });
    }
}
