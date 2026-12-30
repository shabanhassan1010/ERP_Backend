using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ErpSystem.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddEmployeeExits : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "HR_EMPLOYEE_EXIT",
                columns: table => new
                {
                    EmployeeExitId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    EmployeeId = table.Column<int>(type: "int", nullable: false),
                    LeftOn = table.Column<DateOnly>(type: "date", nullable: false),
                    ReturnedOn = table.Column<DateOnly>(type: "date", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "(sysutcdatetime())"),
                    CreatedBy = table.Column<int>(type: "int", nullable: true),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    UpdatedBy = table.Column<int>(type: "int", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_HR_EMPLOYEE_EXIT", x => x.EmployeeExitId);
                    table.CheckConstraint("CK_HR_EMPLOYEE_EXIT_Dates", "[ReturnedOn] IS NULL OR [ReturnedOn] >= [LeftOn]");
                    table.ForeignKey(
                        name: "FK_HR_EMPLOYEE_EXIT_Employee",
                        column: x => x.EmployeeId,
                        principalTable: "HR_EMPLOYEE",
                        principalColumn: "EmployeeId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_HR_EMPLOYEE_EXIT_EmployeeId",
                table: "HR_EMPLOYEE_EXIT",
                column: "EmployeeId");

            migrationBuilder.CreateIndex(
                name: "UX_HR_EMPLOYEE_EXIT_OneOpen",
                table: "HR_EMPLOYEE_EXIT",
                column: "EmployeeId",
                unique: true,
                filter: "[ReturnedOn] IS NULL");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "HR_EMPLOYEE_EXIT");
        }
    }
}
