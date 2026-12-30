using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ErpSystem.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddEmployeeTransfers : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "HR_EMPLOYEE_TRANSFER",
                columns: table => new
                {
                    EmployeeTransferId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    EmployeeId = table.Column<int>(type: "int", nullable: false),
                    OldEmployeeCode = table.Column<string>(type: "varchar(50)", unicode: false, maxLength: 50, nullable: false),
                    FromDepartmentId = table.Column<int>(type: "int", nullable: false),
                    ToDepartmentId = table.Column<int>(type: "int", nullable: false),
                    TransferredOn = table.Column<DateOnly>(type: "date", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "(sysutcdatetime())"),
                    CreatedBy = table.Column<int>(type: "int", nullable: true),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    UpdatedBy = table.Column<int>(type: "int", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_HR_EMPLOYEE_TRANSFER", x => x.EmployeeTransferId);
                    table.CheckConstraint("CK_HR_EMPLOYEE_TRANSFER_Departments", "[FromDepartmentId] <> [ToDepartmentId]");
                    table.ForeignKey(
                        name: "FK_HR_EMPLOYEE_TRANSFER_Employee",
                        column: x => x.EmployeeId,
                        principalTable: "HR_EMPLOYEE",
                        principalColumn: "EmployeeId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_HR_EMPLOYEE_TRANSFER_FromDepartment",
                        column: x => x.FromDepartmentId,
                        principalTable: "HR_DEPARTMENT",
                        principalColumn: "DepartmentId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_HR_EMPLOYEE_TRANSFER_ToDepartment",
                        column: x => x.ToDepartmentId,
                        principalTable: "HR_DEPARTMENT",
                        principalColumn: "DepartmentId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_HR_EMPLOYEE_TRANSFER_EmployeeId",
                table: "HR_EMPLOYEE_TRANSFER",
                column: "EmployeeId");

            migrationBuilder.CreateIndex(
                name: "IX_HR_EMPLOYEE_TRANSFER_FromDepartmentId",
                table: "HR_EMPLOYEE_TRANSFER",
                column: "FromDepartmentId");

            migrationBuilder.CreateIndex(
                name: "IX_HR_EMPLOYEE_TRANSFER_ToDepartmentId",
                table: "HR_EMPLOYEE_TRANSFER",
                column: "ToDepartmentId");

            migrationBuilder.CreateIndex(
                name: "UQ_HR_EMPLOYEE_TRANSFER_OldEmployeeCode",
                table: "HR_EMPLOYEE_TRANSFER",
                column: "OldEmployeeCode",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "HR_EMPLOYEE_TRANSFER");
        }
    }
}
