using System;
using ErpSystem.Infrastructure.DBContext;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace ErpSystem.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class InitialCreate : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "AspNetRoles",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Name = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: false),
                    NormalizedName = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: false),
                    ConcurrencyStamp = table.Column<string>(type: "nvarchar(max)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AspNetRoles", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "AspNetUsers",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    MustChangePassword = table.Column<bool>(type: "bit", nullable: false),
                    UserName = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: false),
                    NormalizedUserName = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: false),
                    Email = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    NormalizedEmail = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    EmailConfirmed = table.Column<bool>(type: "bit", nullable: false),
                    PasswordHash = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    SecurityStamp = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    ConcurrencyStamp = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    PhoneNumber = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    PhoneNumberConfirmed = table.Column<bool>(type: "bit", nullable: false),
                    TwoFactorEnabled = table.Column<bool>(type: "bit", nullable: false),
                    LockoutEnd = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    LockoutEnabled = table.Column<bool>(type: "bit", nullable: false),
                    AccessFailedCount = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AspNetUsers", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "DOCUMENT",
                columns: table => new
                {
                    DocumentId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    FileName = table.Column<string>(type: "nvarchar(260)", maxLength: 260, nullable: false),
                    StoragePath = table.Column<string>(type: "varchar(500)", unicode: false, maxLength: 500, nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "(sysutcdatetime())"),
                    CreatedBy = table.Column<int>(type: "int", nullable: true),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    UpdatedBy = table.Column<int>(type: "int", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DOCUMENT", x => x.DocumentId);
                });

            migrationBuilder.CreateTable(
                name: "HR_COMPANY",
                columns: table => new
                {
                    CompanyId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Code = table.Column<string>(type: "varchar(20)", unicode: false, maxLength: 20, nullable: false),
                    NameEn = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    NameAr = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    ParentCompanyId = table.Column<int>(type: "int", nullable: true),
                    IsActive = table.Column<bool>(type: "bit", nullable: false, defaultValue: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "(sysutcdatetime())"),
                    CreatedBy = table.Column<int>(type: "int", nullable: true),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    UpdatedBy = table.Column<int>(type: "int", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_HR_COMPANY", x => x.CompanyId);
                    table.ForeignKey(
                        name: "FK_HR_COMPANY_ParentCompany",
                        column: x => x.ParentCompanyId,
                        principalTable: "HR_COMPANY",
                        principalColumn: "CompanyId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "HR_DEPARTMENT_TYPE",
                columns: table => new
                {
                    DepartmentTypeId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    NameEn = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    NameAr = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "(sysutcdatetime())"),
                    CreatedBy = table.Column<int>(type: "int", nullable: true),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    UpdatedBy = table.Column<int>(type: "int", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_HR_DEPARTMENT_TYPE", x => x.DepartmentTypeId);
                });

            migrationBuilder.CreateTable(
                name: "HR_JOB_TITLE",
                columns: table => new
                {
                    JobTitleId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    NameEn = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    NameAr = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    PositionLevel = table.Column<byte>(type: "tinyint", nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false, defaultValue: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "(sysutcdatetime())"),
                    CreatedBy = table.Column<int>(type: "int", nullable: true),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    UpdatedBy = table.Column<int>(type: "int", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_HR_JOB_TITLE", x => x.JobTitleId);
                    table.CheckConstraint("CK_HR_JOB_TITLE_PositionLevel", "[PositionLevel] BETWEEN 1 AND 4");
                });

            migrationBuilder.CreateTable(
                name: "LKP_PRIORITY_LEVEL",
                columns: table => new
                {
                    PriorityLevelId = table.Column<byte>(type: "tinyint", nullable: false),
                    Code = table.Column<string>(type: "varchar(20)", unicode: false, maxLength: 20, nullable: false),
                    Rank = table.Column<byte>(type: "tinyint", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "(sysutcdatetime())"),
                    CreatedBy = table.Column<int>(type: "int", nullable: true),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    UpdatedBy = table.Column<int>(type: "int", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_LKP_PRIORITY_LEVEL", x => x.PriorityLevelId);
                });

            migrationBuilder.CreateTable(
                name: "LKP_STATUS_CATEGORY",
                columns: table => new
                {
                    StatusCategoryId = table.Column<byte>(type: "tinyint", nullable: false),
                    Code = table.Column<string>(type: "varchar(20)", unicode: false, maxLength: 20, nullable: false),
                    IsTerminal = table.Column<bool>(type: "bit", nullable: false),
                    CountsAsOpen = table.Column<bool>(type: "bit", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "(sysutcdatetime())"),
                    CreatedBy = table.Column<int>(type: "int", nullable: true),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    UpdatedBy = table.Column<int>(type: "int", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_LKP_STATUS_CATEGORY", x => x.StatusCategoryId);
                });

            migrationBuilder.CreateTable(
                name: "LKP_TEAM_ROLE",
                columns: table => new
                {
                    TeamRoleId = table.Column<byte>(type: "tinyint", nullable: false),
                    Code = table.Column<string>(type: "varchar(20)", unicode: false, maxLength: 20, nullable: false),
                    NameEn = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "(sysutcdatetime())"),
                    CreatedBy = table.Column<int>(type: "int", nullable: true),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    UpdatedBy = table.Column<int>(type: "int", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_LKP_TEAM_ROLE", x => x.TeamRoleId);
                });

            migrationBuilder.CreateTable(
                name: "SLA_CALENDAR",
                columns: table => new
                {
                    CalendarId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Name = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    WorkingDays = table.Column<string>(type: "varchar(30)", unicode: false, maxLength: 30, nullable: false),
                    DayStart = table.Column<TimeOnly>(type: "time", nullable: false),
                    DayEnd = table.Column<TimeOnly>(type: "time", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "(sysutcdatetime())"),
                    CreatedBy = table.Column<int>(type: "int", nullable: true),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    UpdatedBy = table.Column<int>(type: "int", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SLA_CALENDAR", x => x.CalendarId);
                });

            migrationBuilder.CreateTable(
                name: "AspNetRoleClaims",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    RoleId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ClaimType = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    ClaimValue = table.Column<string>(type: "nvarchar(max)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AspNetRoleClaims", x => x.Id);
                    table.ForeignKey(
                        name: "FK_AspNetRoleClaims_AspNetRoles_RoleId",
                        column: x => x.RoleId,
                        principalTable: "AspNetRoles",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "AspNetUserClaims",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    UserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ClaimType = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    ClaimValue = table.Column<string>(type: "nvarchar(max)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AspNetUserClaims", x => x.Id);
                    table.ForeignKey(
                        name: "FK_AspNetUserClaims_AspNetUsers_UserId",
                        column: x => x.UserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "AspNetUserLogins",
                columns: table => new
                {
                    LoginProvider = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    ProviderKey = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    ProviderDisplayName = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    UserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AspNetUserLogins", x => new { x.LoginProvider, x.ProviderKey });
                    table.ForeignKey(
                        name: "FK_AspNetUserLogins_AspNetUsers_UserId",
                        column: x => x.UserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "AspNetUserRoles",
                columns: table => new
                {
                    UserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    RoleId = table.Column<Guid>(type: "uniqueidentifier", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AspNetUserRoles", x => new { x.UserId, x.RoleId });
                    table.ForeignKey(
                        name: "FK_AspNetUserRoles_AspNetRoles_RoleId",
                        column: x => x.RoleId,
                        principalTable: "AspNetRoles",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_AspNetUserRoles_AspNetUsers_UserId",
                        column: x => x.UserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "AspNetUserTokens",
                columns: table => new
                {
                    UserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    LoginProvider = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    Name = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    Value = table.Column<string>(type: "nvarchar(max)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AspNetUserTokens", x => new { x.UserId, x.LoginProvider, x.Name });
                    table.ForeignKey(
                        name: "FK_AspNetUserTokens_AspNetUsers_UserId",
                        column: x => x.UserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "RefreshToken",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    UserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TokenHash = table.Column<string>(type: "varchar(128)", unicode: false, maxLength: 128, nullable: false),
                    ExpiresAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    IsRevoked = table.Column<bool>(type: "bit", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "(sysutcdatetime())"),
                    ReplacedByTokenHash = table.Column<string>(type: "varchar(128)", unicode: false, maxLength: 128, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RefreshToken", x => x.Id);
                    table.ForeignKey(
                        name: "FK_RefreshToken_User",
                        column: x => x.UserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "HR_BRANCH",
                columns: table => new
                {
                    BranchId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    CompanyId = table.Column<int>(type: "int", nullable: false),
                    NameEn = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    NameAr = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    IsActive = table.Column<bool>(type: "bit", nullable: false, defaultValue: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "(sysutcdatetime())"),
                    CreatedBy = table.Column<int>(type: "int", nullable: true),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    UpdatedBy = table.Column<int>(type: "int", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_HR_BRANCH", x => x.BranchId);
                    table.ForeignKey(
                        name: "FK_HR_BRANCH_Company",
                        column: x => x.CompanyId,
                        principalTable: "HR_COMPANY",
                        principalColumn: "CompanyId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "SERVICE_RECIPIENT",
                columns: table => new
                {
                    ServiceRecipientId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    LinkedCompanyId = table.Column<int>(type: "int", nullable: true),
                    NameEn = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false, defaultValue: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "(sysutcdatetime())"),
                    CreatedBy = table.Column<int>(type: "int", nullable: true),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    UpdatedBy = table.Column<int>(type: "int", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SERVICE_RECIPIENT", x => x.ServiceRecipientId);
                    table.ForeignKey(
                        name: "FK_SERVICE_RECIPIENT_LinkedCompany",
                        column: x => x.LinkedCompanyId,
                        principalTable: "HR_COMPANY",
                        principalColumn: "CompanyId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "SLA_CALENDAR_HOLIDAY",
                columns: table => new
                {
                    CalendarId = table.Column<int>(type: "int", nullable: false),
                    HolidayDate = table.Column<DateOnly>(type: "date", nullable: false),
                    Name = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "(sysutcdatetime())"),
                    CreatedBy = table.Column<int>(type: "int", nullable: true),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    UpdatedBy = table.Column<int>(type: "int", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SLA_CALENDAR_HOLIDAY", x => new { x.CalendarId, x.HolidayDate });
                    table.ForeignKey(
                        name: "FK_SLA_CALENDAR_HOLIDAY_Calendar",
                        column: x => x.CalendarId,
                        principalTable: "SLA_CALENDAR",
                        principalColumn: "CalendarId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "HR_DEPARTMENT",
                columns: table => new
                {
                    DepartmentId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    CompanyId = table.Column<int>(type: "int", nullable: false),
                    BranchId = table.Column<int>(type: "int", nullable: true),
                    DepartmentTypeId = table.Column<int>(type: "int", nullable: true),
                    Code = table.Column<string>(type: "varchar(20)", unicode: false, maxLength: 20, nullable: false),
                    NameEn = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    NameAr = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    IsActive = table.Column<bool>(type: "bit", nullable: false, defaultValue: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "(sysutcdatetime())"),
                    CreatedBy = table.Column<int>(type: "int", nullable: true),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    UpdatedBy = table.Column<int>(type: "int", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_HR_DEPARTMENT", x => x.DepartmentId);
                    table.UniqueConstraint("AK_HR_DEPARTMENT_DepartmentId_CompanyId", x => new { x.DepartmentId, x.CompanyId });
                    table.ForeignKey(
                        name: "FK_HR_DEPARTMENT_Branch",
                        column: x => x.BranchId,
                        principalTable: "HR_BRANCH",
                        principalColumn: "BranchId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_HR_DEPARTMENT_Company",
                        column: x => x.CompanyId,
                        principalTable: "HR_COMPANY",
                        principalColumn: "CompanyId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_HR_DEPARTMENT_DepartmentType",
                        column: x => x.DepartmentTypeId,
                        principalTable: "HR_DEPARTMENT_TYPE",
                        principalColumn: "DepartmentTypeId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "HR_EMPLOYEE",
                columns: table => new
                {
                    EmployeeId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    EmployeeCode = table.Column<string>(type: "varchar(20)", unicode: false, maxLength: 20, nullable: false),
                    CompanyId = table.Column<int>(type: "int", nullable: false),
                    DepartmentId = table.Column<int>(type: "int", nullable: false),
                    JobTitleId = table.Column<int>(type: "int", nullable: false),
                    PositionLevel = table.Column<byte>(type: "tinyint", nullable: false),
                    ManagerEmployeeId = table.Column<int>(type: "int", nullable: true),
                    ManagerLevel = table.Column<byte>(type: "tinyint", nullable: true),
                    OwnerCompanyId = table.Column<int>(type: "int", nullable: true, computedColumnSql: "CASE WHEN [PositionLevel] = 2 THEN [CompanyId] END", stored: true),
                    UserId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    NameEn = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    NameAr = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    Email = table.Column<string>(type: "varchar(256)", unicode: false, maxLength: 256, nullable: true),
                    HireDate = table.Column<DateOnly>(type: "date", nullable: true),
                    IsActive = table.Column<bool>(type: "bit", nullable: false, defaultValue: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "(sysutcdatetime())"),
                    CreatedBy = table.Column<int>(type: "int", nullable: true),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    UpdatedBy = table.Column<int>(type: "int", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_HR_EMPLOYEE", x => x.EmployeeId);
                    table.CheckConstraint("CK_HR_EMPLOYEE_ReportingLine", "([PositionLevel] = 1 AND [ManagerEmployeeId] IS NULL AND [ManagerLevel] IS NULL) OR ([PositionLevel] > 1 AND [ManagerEmployeeId] IS NOT NULL AND [ManagerLevel] IS NOT NULL AND [ManagerLevel] < [PositionLevel])");
                    table.ForeignKey(
                        name: "FK_HR_EMPLOYEE_Company",
                        column: x => x.CompanyId,
                        principalTable: "HR_COMPANY",
                        principalColumn: "CompanyId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_HR_EMPLOYEE_Department",
                        column: x => x.DepartmentId,
                        principalTable: "HR_DEPARTMENT",
                        principalColumn: "DepartmentId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_HR_EMPLOYEE_JobTitle",
                        column: x => x.JobTitleId,
                        principalTable: "HR_JOB_TITLE",
                        principalColumn: "JobTitleId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_HR_EMPLOYEE_Manager",
                        column: x => x.ManagerEmployeeId,
                        principalTable: "HR_EMPLOYEE",
                        principalColumn: "EmployeeId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_HR_EMPLOYEE_User",
                        column: x => x.UserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "WORK_DOMAIN",
                columns: table => new
                {
                    WorkDomainId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Code = table.Column<string>(type: "varchar(20)", unicode: false, maxLength: 20, nullable: false),
                    NameEn = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    NameAr = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    OwnerDepartmentId = table.Column<int>(type: "int", nullable: false),
                    CompanyId = table.Column<int>(type: "int", nullable: false),
                    TicketsEnabled = table.Column<bool>(type: "bit", nullable: false),
                    TasksEnabled = table.Column<bool>(type: "bit", nullable: false),
                    ProjectsEnabled = table.Column<bool>(type: "bit", nullable: false),
                    SlaEnabled = table.Column<bool>(type: "bit", nullable: false),
                    EvaluationEnabled = table.Column<bool>(type: "bit", nullable: false),
                    AllowSelfClaim = table.Column<bool>(type: "bit", nullable: false),
                    RequireReassignReason = table.Column<bool>(type: "bit", nullable: false),
                    AutoCloseResolvedAfterDays = table.Column<int>(type: "int", nullable: true),
                    CalendarId = table.Column<int>(type: "int", nullable: true),
                    IsSharedService = table.Column<bool>(type: "bit", nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "(sysutcdatetime())"),
                    CreatedBy = table.Column<int>(type: "int", nullable: true),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    UpdatedBy = table.Column<int>(type: "int", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_WORK_DOMAIN", x => x.WorkDomainId);
                    table.CheckConstraint("CK_WORK_DOMAIN_NeedsCalendar", "([SlaEnabled] = 0 AND [AutoCloseResolvedAfterDays] IS NULL) OR [CalendarId] IS NOT NULL");
                    table.CheckConstraint("CK_WORK_DOMAIN_SharedNeedsSla", "[IsSharedService] = 0 OR [SlaEnabled] = 1");
                    table.ForeignKey(
                        name: "FK_WORK_DOMAIN_Calendar",
                        column: x => x.CalendarId,
                        principalTable: "SLA_CALENDAR",
                        principalColumn: "CalendarId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_WORK_DOMAIN_Company",
                        column: x => x.CompanyId,
                        principalTable: "HR_COMPANY",
                        principalColumn: "CompanyId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_WORK_DOMAIN_OwnerDepartment",
                        columns: x => new { x.OwnerDepartmentId, x.CompanyId },
                        principalTable: "HR_DEPARTMENT",
                        principalColumns: new[] { "DepartmentId", "CompanyId" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "HR_DEPARTMENT_ROLE",
                columns: table => new
                {
                    DepartmentRoleId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    DepartmentId = table.Column<int>(type: "int", nullable: false),
                    EmployeeId = table.Column<int>(type: "int", nullable: false),
                    IsManager = table.Column<bool>(type: "bit", nullable: false),
                    IsSupervisor = table.Column<bool>(type: "bit", nullable: false),
                    ValidFrom = table.Column<DateTime>(type: "datetime2", nullable: false),
                    ValidTo = table.Column<DateTime>(type: "datetime2", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "(sysutcdatetime())"),
                    CreatedBy = table.Column<int>(type: "int", nullable: true),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    UpdatedBy = table.Column<int>(type: "int", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_HR_DEPARTMENT_ROLE", x => x.DepartmentRoleId);
                    table.CheckConstraint("CK_HR_DEPARTMENT_ROLE_HasRole", "[IsManager] = 1 OR [IsSupervisor] = 1");
                    table.ForeignKey(
                        name: "FK_HR_DEPARTMENT_ROLE_Department",
                        column: x => x.DepartmentId,
                        principalTable: "HR_DEPARTMENT",
                        principalColumn: "DepartmentId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_HR_DEPARTMENT_ROLE_Employee",
                        column: x => x.EmployeeId,
                        principalTable: "HR_EMPLOYEE",
                        principalColumn: "EmployeeId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "TEAM",
                columns: table => new
                {
                    TeamId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    DepartmentId = table.Column<int>(type: "int", nullable: false),
                    NameEn = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    NameAr = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    Description = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    IsActive = table.Column<bool>(type: "bit", nullable: false),
                    DeactivatedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    DeactivatedBy = table.Column<int>(type: "int", nullable: true),
                    DeactivationReason = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "(sysutcdatetime())"),
                    CreatedBy = table.Column<int>(type: "int", nullable: true),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    UpdatedBy = table.Column<int>(type: "int", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TEAM", x => x.TeamId);
                    table.ForeignKey(
                        name: "FK_TEAM_DeactivatedByEmployee",
                        column: x => x.DeactivatedBy,
                        principalTable: "HR_EMPLOYEE",
                        principalColumn: "EmployeeId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_TEAM_Department",
                        column: x => x.DepartmentId,
                        principalTable: "HR_DEPARTMENT",
                        principalColumn: "DepartmentId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "DOMAIN_PRIORITY",
                columns: table => new
                {
                    PriorityId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    WorkDomainId = table.Column<int>(type: "int", nullable: false),
                    PriorityLevelId = table.Column<byte>(type: "tinyint", nullable: false),
                    NameEn = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    NameAr = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    Color = table.Column<string>(type: "varchar(7)", unicode: false, maxLength: 7, nullable: true),
                    IsDefault = table.Column<bool>(type: "bit", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "(sysutcdatetime())"),
                    CreatedBy = table.Column<int>(type: "int", nullable: true),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    UpdatedBy = table.Column<int>(type: "int", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DOMAIN_PRIORITY", x => x.PriorityId);
                    table.UniqueConstraint("AK_DOMAIN_PRIORITY_Priority_WorkDomain", x => new { x.PriorityId, x.WorkDomainId });
                    table.ForeignKey(
                        name: "FK_DOMAIN_PRIORITY_PriorityLevel",
                        column: x => x.PriorityLevelId,
                        principalTable: "LKP_PRIORITY_LEVEL",
                        principalColumn: "PriorityLevelId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_DOMAIN_PRIORITY_WorkDomain",
                        column: x => x.WorkDomainId,
                        principalTable: "WORK_DOMAIN",
                        principalColumn: "WorkDomainId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "NOTIFICATION_RULE",
                columns: table => new
                {
                    NotificationRuleId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    WorkDomainId = table.Column<int>(type: "int", nullable: false),
                    EventType = table.Column<string>(type: "varchar(40)", unicode: false, maxLength: 40, nullable: false),
                    RecipientRole = table.Column<string>(type: "varchar(200)", unicode: false, maxLength: 200, nullable: false),
                    Channel = table.Column<byte>(type: "tinyint", nullable: false),
                    IsEnabled = table.Column<bool>(type: "bit", nullable: false, defaultValue: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "(sysutcdatetime())"),
                    CreatedBy = table.Column<int>(type: "int", nullable: true),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    UpdatedBy = table.Column<int>(type: "int", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_NOTIFICATION_RULE", x => x.NotificationRuleId);
                    table.ForeignKey(
                        name: "FK_NOTIFICATION_RULE_WorkDomain",
                        column: x => x.WorkDomainId,
                        principalTable: "WORK_DOMAIN",
                        principalColumn: "WorkDomainId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "NUMBER_SEQUENCE",
                columns: table => new
                {
                    WorkDomainId = table.Column<int>(type: "int", nullable: false),
                    ItemKind = table.Column<byte>(type: "tinyint", nullable: false),
                    Year = table.Column<int>(type: "int", nullable: false),
                    NextValue = table.Column<int>(type: "int", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "(sysutcdatetime())"),
                    CreatedBy = table.Column<int>(type: "int", nullable: true),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    UpdatedBy = table.Column<int>(type: "int", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_NUMBER_SEQUENCE", x => new { x.WorkDomainId, x.ItemKind, x.Year });
                    table.ForeignKey(
                        name: "FK_NUMBER_SEQUENCE_WorkDomain",
                        column: x => x.WorkDomainId,
                        principalTable: "WORK_DOMAIN",
                        principalColumn: "WorkDomainId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "PROJECT_TYPE",
                columns: table => new
                {
                    ProjectTypeId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    WorkDomainId = table.Column<int>(type: "int", nullable: false),
                    NameEn = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "(sysutcdatetime())"),
                    CreatedBy = table.Column<int>(type: "int", nullable: true),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    UpdatedBy = table.Column<int>(type: "int", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PROJECT_TYPE", x => x.ProjectTypeId);
                    table.ForeignKey(
                        name: "FK_PROJECT_TYPE_WorkDomain",
                        column: x => x.WorkDomainId,
                        principalTable: "WORK_DOMAIN",
                        principalColumn: "WorkDomainId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "REASON_LIST",
                columns: table => new
                {
                    ReasonListId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    WorkDomainId = table.Column<int>(type: "int", nullable: false),
                    Purpose = table.Column<string>(type: "varchar(20)", unicode: false, maxLength: 20, nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "(sysutcdatetime())"),
                    CreatedBy = table.Column<int>(type: "int", nullable: true),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    UpdatedBy = table.Column<int>(type: "int", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_REASON_LIST", x => x.ReasonListId);
                    table.ForeignKey(
                        name: "FK_REASON_LIST_WorkDomain",
                        column: x => x.WorkDomainId,
                        principalTable: "WORK_DOMAIN",
                        principalColumn: "WorkDomainId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "SLA_POLICY",
                columns: table => new
                {
                    SlaPolicyId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    WorkDomainId = table.Column<int>(type: "int", nullable: false),
                    Name = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    IsDefault = table.Column<bool>(type: "bit", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "(sysutcdatetime())"),
                    CreatedBy = table.Column<int>(type: "int", nullable: true),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    UpdatedBy = table.Column<int>(type: "int", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SLA_POLICY", x => x.SlaPolicyId);
                    table.UniqueConstraint("AK_SLA_POLICY_SlaPolicy_WorkDomain", x => new { x.SlaPolicyId, x.WorkDomainId });
                    table.ForeignKey(
                        name: "FK_SLA_POLICY_WorkDomain",
                        column: x => x.WorkDomainId,
                        principalTable: "WORK_DOMAIN",
                        principalColumn: "WorkDomainId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "TICKET_TYPE",
                columns: table => new
                {
                    TicketTypeId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    WorkDomainId = table.Column<int>(type: "int", nullable: false),
                    Code = table.Column<string>(type: "varchar(20)", unicode: false, maxLength: 20, nullable: false),
                    NameEn = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "(sysutcdatetime())"),
                    CreatedBy = table.Column<int>(type: "int", nullable: true),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    UpdatedBy = table.Column<int>(type: "int", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TICKET_TYPE", x => x.TicketTypeId);
                    table.UniqueConstraint("AK_TICKET_TYPE_TicketType_WorkDomain", x => new { x.TicketTypeId, x.WorkDomainId });
                    table.ForeignKey(
                        name: "FK_TICKET_TYPE_WorkDomain",
                        column: x => x.WorkDomainId,
                        principalTable: "WORK_DOMAIN",
                        principalColumn: "WorkDomainId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "WORK_DOMAIN_STAFF",
                columns: table => new
                {
                    WorkDomainStaffId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    WorkDomainId = table.Column<int>(type: "int", nullable: false),
                    EmployeeId = table.Column<int>(type: "int", nullable: false),
                    Role = table.Column<byte>(type: "tinyint", nullable: false),
                    ValidFrom = table.Column<DateTime>(type: "datetime2", nullable: false),
                    ValidTo = table.Column<DateTime>(type: "datetime2", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "(sysutcdatetime())"),
                    CreatedBy = table.Column<int>(type: "int", nullable: true),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    UpdatedBy = table.Column<int>(type: "int", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_WORK_DOMAIN_STAFF", x => x.WorkDomainStaffId);
                    table.ForeignKey(
                        name: "FK_WORK_DOMAIN_STAFF_Employee",
                        column: x => x.EmployeeId,
                        principalTable: "HR_EMPLOYEE",
                        principalColumn: "EmployeeId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_WORK_DOMAIN_STAFF_WorkDomain",
                        column: x => x.WorkDomainId,
                        principalTable: "WORK_DOMAIN",
                        principalColumn: "WorkDomainId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "WORKFLOW_STATUS",
                columns: table => new
                {
                    StatusId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    WorkDomainId = table.Column<int>(type: "int", nullable: false),
                    ItemKind = table.Column<byte>(type: "tinyint", nullable: false),
                    StatusCategoryId = table.Column<byte>(type: "tinyint", nullable: false),
                    NameEn = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    NameAr = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    Color = table.Column<string>(type: "varchar(7)", unicode: false, maxLength: 7, nullable: true),
                    SortOrder = table.Column<int>(type: "int", nullable: false),
                    IsInitial = table.Column<bool>(type: "bit", nullable: false),
                    PausesSla = table.Column<bool>(type: "bit", nullable: false),
                    CountsAsHandlingTime = table.Column<bool>(type: "bit", nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false, defaultValue: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "(sysutcdatetime())"),
                    CreatedBy = table.Column<int>(type: "int", nullable: true),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    UpdatedBy = table.Column<int>(type: "int", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_WORKFLOW_STATUS", x => x.StatusId);
                    table.UniqueConstraint("AK_WORKFLOW_STATUS_Status_StatusCategory_WorkDomain_ItemKind", x => new { x.StatusId, x.StatusCategoryId, x.WorkDomainId, x.ItemKind });
                    table.ForeignKey(
                        name: "FK_WORKFLOW_STATUS_StatusCategory",
                        column: x => x.StatusCategoryId,
                        principalTable: "LKP_STATUS_CATEGORY",
                        principalColumn: "StatusCategoryId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_WORKFLOW_STATUS_WorkDomain",
                        column: x => x.WorkDomainId,
                        principalTable: "WORK_DOMAIN",
                        principalColumn: "WorkDomainId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "TEAM_EVENT",
                columns: table => new
                {
                    TeamEventId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    TeamId = table.Column<int>(type: "int", nullable: false),
                    EventType = table.Column<string>(type: "varchar(30)", unicode: false, maxLength: 30, nullable: false),
                    ActorEmployeeId = table.Column<int>(type: "int", nullable: true),
                    OccurredAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    DataJson = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "(sysutcdatetime())"),
                    CreatedBy = table.Column<int>(type: "int", nullable: true),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    UpdatedBy = table.Column<int>(type: "int", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TEAM_EVENT", x => x.TeamEventId);
                    table.ForeignKey(
                        name: "FK_TEAM_EVENT_ActorEmployee",
                        column: x => x.ActorEmployeeId,
                        principalTable: "HR_EMPLOYEE",
                        principalColumn: "EmployeeId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_TEAM_EVENT_Team",
                        column: x => x.TeamId,
                        principalTable: "TEAM",
                        principalColumn: "TeamId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "TEAM_MEMBER",
                columns: table => new
                {
                    TeamMemberId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    TeamId = table.Column<int>(type: "int", nullable: false),
                    EmployeeId = table.Column<int>(type: "int", nullable: false),
                    Role = table.Column<byte>(type: "tinyint", nullable: false),
                    CanAssign = table.Column<bool>(type: "bit", nullable: false),
                    ValidFrom = table.Column<DateTime>(type: "datetime2", nullable: false),
                    ValidTo = table.Column<DateTime>(type: "datetime2", nullable: true),
                    AddedBy = table.Column<int>(type: "int", nullable: true),
                    EndedBy = table.Column<int>(type: "int", nullable: true),
                    EndReason = table.Column<byte>(type: "tinyint", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "(sysutcdatetime())"),
                    CreatedBy = table.Column<int>(type: "int", nullable: true),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    UpdatedBy = table.Column<int>(type: "int", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TEAM_MEMBER", x => x.TeamMemberId);
                    table.CheckConstraint("CK_TEAM_MEMBER_Dates", "[ValidTo] > [ValidFrom]");
                    table.ForeignKey(
                        name: "FK_TEAM_MEMBER_AddedByEmployee",
                        column: x => x.AddedBy,
                        principalTable: "HR_EMPLOYEE",
                        principalColumn: "EmployeeId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_TEAM_MEMBER_Employee",
                        column: x => x.EmployeeId,
                        principalTable: "HR_EMPLOYEE",
                        principalColumn: "EmployeeId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_TEAM_MEMBER_EndedByEmployee",
                        column: x => x.EndedBy,
                        principalTable: "HR_EMPLOYEE",
                        principalColumn: "EmployeeId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_TEAM_MEMBER_Team",
                        column: x => x.TeamId,
                        principalTable: "TEAM",
                        principalColumn: "TeamId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_TEAM_MEMBER_TeamRole",
                        column: x => x.Role,
                        principalTable: "LKP_TEAM_ROLE",
                        principalColumn: "TeamRoleId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "REASON_ITEM",
                columns: table => new
                {
                    ReasonItemId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ReasonListId = table.Column<int>(type: "int", nullable: false),
                    NameEn = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    RequiresText = table.Column<bool>(type: "bit", nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false, defaultValue: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "(sysutcdatetime())"),
                    CreatedBy = table.Column<int>(type: "int", nullable: true),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    UpdatedBy = table.Column<int>(type: "int", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_REASON_ITEM", x => x.ReasonItemId);
                    table.ForeignKey(
                        name: "FK_REASON_ITEM_ReasonList",
                        column: x => x.ReasonListId,
                        principalTable: "REASON_LIST",
                        principalColumn: "ReasonListId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "SERVICE_AGREEMENT",
                columns: table => new
                {
                    AgreementId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    WorkDomainId = table.Column<int>(type: "int", nullable: false),
                    ServiceRecipientId = table.Column<int>(type: "int", nullable: false),
                    SlaPolicyId = table.Column<int>(type: "int", nullable: false),
                    CalendarId = table.Column<int>(type: "int", nullable: false),
                    ValidFrom = table.Column<DateOnly>(type: "date", nullable: false),
                    ValidTo = table.Column<DateOnly>(type: "date", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "(sysutcdatetime())"),
                    CreatedBy = table.Column<int>(type: "int", nullable: true),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    UpdatedBy = table.Column<int>(type: "int", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SERVICE_AGREEMENT", x => x.AgreementId);
                    table.UniqueConstraint("AK_SERVICE_AGREEMENT_Agreement_WorkDomain", x => new { x.AgreementId, x.WorkDomainId });
                    table.CheckConstraint("CK_SERVICE_AGREEMENT_Dates", "[ValidTo] IS NULL OR [ValidTo] >= [ValidFrom]");
                    table.ForeignKey(
                        name: "FK_SERVICE_AGREEMENT_Calendar",
                        column: x => x.CalendarId,
                        principalTable: "SLA_CALENDAR",
                        principalColumn: "CalendarId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_SERVICE_AGREEMENT_ServiceRecipient",
                        column: x => x.ServiceRecipientId,
                        principalTable: "SERVICE_RECIPIENT",
                        principalColumn: "ServiceRecipientId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_SERVICE_AGREEMENT_SlaPolicy",
                        columns: x => new { x.SlaPolicyId, x.WorkDomainId },
                        principalTable: "SLA_POLICY",
                        principalColumns: new[] { "SlaPolicyId", "WorkDomainId" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_SERVICE_AGREEMENT_WorkDomain",
                        column: x => x.WorkDomainId,
                        principalTable: "WORK_DOMAIN",
                        principalColumn: "WorkDomainId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "SLA_TARGET",
                columns: table => new
                {
                    SlaTargetId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    SlaPolicyId = table.Column<int>(type: "int", nullable: false),
                    PriorityLevelId = table.Column<byte>(type: "tinyint", nullable: false),
                    Metric = table.Column<byte>(type: "tinyint", nullable: false),
                    TargetMinutes = table.Column<int>(type: "int", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "(sysutcdatetime())"),
                    CreatedBy = table.Column<int>(type: "int", nullable: true),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    UpdatedBy = table.Column<int>(type: "int", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SLA_TARGET", x => x.SlaTargetId);
                    table.ForeignKey(
                        name: "FK_SLA_TARGET_PriorityLevel",
                        column: x => x.PriorityLevelId,
                        principalTable: "LKP_PRIORITY_LEVEL",
                        principalColumn: "PriorityLevelId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_SLA_TARGET_SlaPolicy",
                        column: x => x.SlaPolicyId,
                        principalTable: "SLA_POLICY",
                        principalColumn: "SlaPolicyId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "WORK_CATEGORY",
                columns: table => new
                {
                    CategoryId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    WorkDomainId = table.Column<int>(type: "int", nullable: false),
                    ParentCategoryId = table.Column<int>(type: "int", nullable: true),
                    NameEn = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    NameAr = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    DefaultTeamId = table.Column<int>(type: "int", nullable: true),
                    DefaultPriorityId = table.Column<int>(type: "int", nullable: true),
                    SlaPolicyId = table.Column<int>(type: "int", nullable: true),
                    IsConfidential = table.Column<bool>(type: "bit", nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false, defaultValue: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "(sysutcdatetime())"),
                    CreatedBy = table.Column<int>(type: "int", nullable: true),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    UpdatedBy = table.Column<int>(type: "int", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_WORK_CATEGORY", x => x.CategoryId);
                    table.UniqueConstraint("AK_WORK_CATEGORY_Category_WorkDomain", x => new { x.CategoryId, x.WorkDomainId });
                    table.ForeignKey(
                        name: "FK_WORK_CATEGORY_DefaultPriority",
                        column: x => x.DefaultPriorityId,
                        principalTable: "DOMAIN_PRIORITY",
                        principalColumn: "PriorityId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_WORK_CATEGORY_DefaultTeam",
                        column: x => x.DefaultTeamId,
                        principalTable: "TEAM",
                        principalColumn: "TeamId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_WORK_CATEGORY_ParentCategory",
                        column: x => x.ParentCategoryId,
                        principalTable: "WORK_CATEGORY",
                        principalColumn: "CategoryId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_WORK_CATEGORY_SlaPolicy",
                        column: x => x.SlaPolicyId,
                        principalTable: "SLA_POLICY",
                        principalColumn: "SlaPolicyId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_WORK_CATEGORY_WorkDomain",
                        column: x => x.WorkDomainId,
                        principalTable: "WORK_DOMAIN",
                        principalColumn: "WorkDomainId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "WORK_ITEM",
                columns: table => new
                {
                    WorkItemId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ItemKind = table.Column<byte>(type: "tinyint", nullable: false),
                    WorkDomainId = table.Column<int>(type: "int", nullable: false),
                    ReferenceNo = table.Column<string>(type: "varchar(30)", unicode: false, maxLength: 30, nullable: false),
                    Title = table.Column<string>(type: "nvarchar(250)", maxLength: 250, nullable: false),
                    Description = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    StatusId = table.Column<int>(type: "int", nullable: false),
                    StatusCategoryId = table.Column<byte>(type: "tinyint", nullable: false),
                    PriorityId = table.Column<int>(type: "int", nullable: false),
                    IsConfidential = table.Column<bool>(type: "bit", nullable: false),
                    CreatedByUserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "(sysutcdatetime())"),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    UpdatedBy = table.Column<int>(type: "int", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_WORK_ITEM", x => x.WorkItemId);
                    table.UniqueConstraint("AK_WORK_ITEM_WorkItem_ItemKind", x => new { x.WorkItemId, x.ItemKind });
                    table.UniqueConstraint("AK_WORK_ITEM_WorkItem_ItemKind_WorkDomain", x => new { x.WorkItemId, x.ItemKind, x.WorkDomainId });
                    table.ForeignKey(
                        name: "FK_WORK_ITEM_CreatedByUser",
                        column: x => x.CreatedByUserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_WORK_ITEM_Priority",
                        columns: x => new { x.PriorityId, x.WorkDomainId },
                        principalTable: "DOMAIN_PRIORITY",
                        principalColumns: new[] { "PriorityId", "WorkDomainId" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_WORK_ITEM_Status",
                        columns: x => new { x.StatusId, x.StatusCategoryId, x.WorkDomainId, x.ItemKind },
                        principalTable: "WORKFLOW_STATUS",
                        principalColumns: new[] { "StatusId", "StatusCategoryId", "WorkDomainId", "ItemKind" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_WORK_ITEM_StatusCategory",
                        column: x => x.StatusCategoryId,
                        principalTable: "LKP_STATUS_CATEGORY",
                        principalColumn: "StatusCategoryId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_WORK_ITEM_WorkDomain",
                        column: x => x.WorkDomainId,
                        principalTable: "WORK_DOMAIN",
                        principalColumn: "WorkDomainId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "WORKFLOW_TRANSITION",
                columns: table => new
                {
                    TransitionId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    FromStatusId = table.Column<int>(type: "int", nullable: false),
                    ToStatusId = table.Column<int>(type: "int", nullable: false),
                    ActionCode = table.Column<string>(type: "varchar(30)", unicode: false, maxLength: 30, nullable: false),
                    NameEn = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    RequiresReason = table.Column<bool>(type: "bit", nullable: false),
                    ReasonListId = table.Column<int>(type: "int", nullable: true),
                    AllowedActors = table.Column<string>(type: "varchar(200)", unicode: false, maxLength: 200, nullable: false),
                    RequiresApproval = table.Column<bool>(type: "bit", nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false, defaultValue: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "(sysutcdatetime())"),
                    CreatedBy = table.Column<int>(type: "int", nullable: true),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    UpdatedBy = table.Column<int>(type: "int", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_WORKFLOW_TRANSITION", x => x.TransitionId);
                    table.ForeignKey(
                        name: "FK_WORKFLOW_TRANSITION_FromStatus",
                        column: x => x.FromStatusId,
                        principalTable: "WORKFLOW_STATUS",
                        principalColumn: "StatusId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_WORKFLOW_TRANSITION_ReasonList",
                        column: x => x.ReasonListId,
                        principalTable: "REASON_LIST",
                        principalColumn: "ReasonListId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_WORKFLOW_TRANSITION_ToStatus",
                        column: x => x.ToStatusId,
                        principalTable: "WORKFLOW_STATUS",
                        principalColumn: "StatusId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "SERVICE_AGREEMENT_RULE",
                columns: table => new
                {
                    AgreementRuleId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    AgreementId = table.Column<int>(type: "int", nullable: false),
                    WorkDomainId = table.Column<int>(type: "int", nullable: false),
                    CategoryId = table.Column<int>(type: "int", nullable: false),
                    DefaultTeamId = table.Column<int>(type: "int", nullable: true),
                    SlaPolicyId = table.Column<int>(type: "int", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "(sysutcdatetime())"),
                    CreatedBy = table.Column<int>(type: "int", nullable: true),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    UpdatedBy = table.Column<int>(type: "int", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SERVICE_AGREEMENT_RULE", x => x.AgreementRuleId);
                    table.CheckConstraint("CK_SERVICE_AGREEMENT_RULE_NotEmpty", "[DefaultTeamId] IS NOT NULL OR [SlaPolicyId] IS NOT NULL");
                    table.ForeignKey(
                        name: "FK_SERVICE_AGREEMENT_RULE_Agreement",
                        columns: x => new { x.AgreementId, x.WorkDomainId },
                        principalTable: "SERVICE_AGREEMENT",
                        principalColumns: new[] { "AgreementId", "WorkDomainId" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_SERVICE_AGREEMENT_RULE_Category",
                        columns: x => new { x.CategoryId, x.WorkDomainId },
                        principalTable: "WORK_CATEGORY",
                        principalColumns: new[] { "CategoryId", "WorkDomainId" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_SERVICE_AGREEMENT_RULE_DefaultTeam",
                        column: x => x.DefaultTeamId,
                        principalTable: "TEAM",
                        principalColumn: "TeamId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_SERVICE_AGREEMENT_RULE_SlaPolicy",
                        columns: x => new { x.SlaPolicyId, x.WorkDomainId },
                        principalTable: "SLA_POLICY",
                        principalColumns: new[] { "SlaPolicyId", "WorkDomainId" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_SERVICE_AGREEMENT_RULE_WorkDomain",
                        column: x => x.WorkDomainId,
                        principalTable: "WORK_DOMAIN",
                        principalColumn: "WorkDomainId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "OUTBOX_MESSAGE",
                columns: table => new
                {
                    OutboxId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    WorkItemId = table.Column<long>(type: "bigint", nullable: true),
                    MessageType = table.Column<string>(type: "varchar(50)", unicode: false, maxLength: 50, nullable: false),
                    PayloadJson = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    ProcessedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    Attempts = table.Column<int>(type: "int", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "(sysutcdatetime())"),
                    CreatedBy = table.Column<int>(type: "int", nullable: true),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    UpdatedBy = table.Column<int>(type: "int", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_OUTBOX_MESSAGE", x => x.OutboxId);
                    table.ForeignKey(
                        name: "FK_OUTBOX_MESSAGE_WorkItem",
                        column: x => x.WorkItemId,
                        principalTable: "WORK_ITEM",
                        principalColumn: "WorkItemId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "TICKET",
                columns: table => new
                {
                    WorkItemId = table.Column<long>(type: "bigint", nullable: false),
                    ItemKind = table.Column<byte>(type: "tinyint", nullable: false),
                    WorkDomainId = table.Column<int>(type: "int", nullable: false),
                    TicketTypeId = table.Column<int>(type: "int", nullable: false),
                    CategoryId = table.Column<int>(type: "int", nullable: false),
                    RequesterEmployeeId = table.Column<int>(type: "int", nullable: false),
                    RequesterDepartmentId = table.Column<int>(type: "int", nullable: false),
                    RequesterCompanyId = table.Column<int>(type: "int", nullable: false),
                    ServiceRecipientId = table.Column<int>(type: "int", nullable: true),
                    ResponsibleTeamId = table.Column<int>(type: "int", nullable: true),
                    AccountableEmployeeId = table.Column<int>(type: "int", nullable: true),
                    FirstRespondedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ResolvedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ClosedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "(sysutcdatetime())"),
                    CreatedBy = table.Column<int>(type: "int", nullable: true),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    UpdatedBy = table.Column<int>(type: "int", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TICKET", x => x.WorkItemId);
                    table.CheckConstraint("CK_TICKET_ItemKind", "[ItemKind] = 1");
                    table.ForeignKey(
                        name: "FK_TICKET_AccountableEmployee",
                        column: x => x.AccountableEmployeeId,
                        principalTable: "HR_EMPLOYEE",
                        principalColumn: "EmployeeId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_TICKET_Category",
                        columns: x => new { x.CategoryId, x.WorkDomainId },
                        principalTable: "WORK_CATEGORY",
                        principalColumns: new[] { "CategoryId", "WorkDomainId" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_TICKET_Requester",
                        column: x => x.RequesterEmployeeId,
                        principalTable: "HR_EMPLOYEE",
                        principalColumn: "EmployeeId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_TICKET_RequesterCompany",
                        column: x => x.RequesterCompanyId,
                        principalTable: "HR_COMPANY",
                        principalColumn: "CompanyId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_TICKET_RequesterDepartment",
                        column: x => x.RequesterDepartmentId,
                        principalTable: "HR_DEPARTMENT",
                        principalColumn: "DepartmentId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_TICKET_ResponsibleTeam",
                        column: x => x.ResponsibleTeamId,
                        principalTable: "TEAM",
                        principalColumn: "TeamId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_TICKET_ServiceRecipient",
                        column: x => x.ServiceRecipientId,
                        principalTable: "SERVICE_RECIPIENT",
                        principalColumn: "ServiceRecipientId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_TICKET_TicketType",
                        columns: x => new { x.TicketTypeId, x.WorkDomainId },
                        principalTable: "TICKET_TYPE",
                        principalColumns: new[] { "TicketTypeId", "WorkDomainId" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_TICKET_WorkDomain",
                        column: x => x.WorkDomainId,
                        principalTable: "WORK_DOMAIN",
                        principalColumn: "WorkDomainId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_TICKET_WorkItem",
                        columns: x => new { x.WorkItemId, x.ItemKind, x.WorkDomainId },
                        principalTable: "WORK_ITEM",
                        principalColumns: new[] { "WorkItemId", "ItemKind", "WorkDomainId" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "WORK_ITEM_ASSIGNMENT",
                columns: table => new
                {
                    WorkItemAssignmentId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    WorkItemId = table.Column<long>(type: "bigint", nullable: false),
                    TeamId = table.Column<int>(type: "int", nullable: true),
                    EmployeeId = table.Column<int>(type: "int", nullable: true),
                    AssignmentType = table.Column<byte>(type: "tinyint", nullable: false),
                    AssignedBy = table.Column<int>(type: "int", nullable: true),
                    AssignedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    EndedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ReasonItemId = table.Column<int>(type: "int", nullable: true),
                    Reason = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "(sysutcdatetime())"),
                    CreatedBy = table.Column<int>(type: "int", nullable: true),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    UpdatedBy = table.Column<int>(type: "int", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_WORK_ITEM_ASSIGNMENT", x => x.WorkItemAssignmentId);
                    table.ForeignKey(
                        name: "FK_WORK_ITEM_ASSIGNMENT_AssignedByEmployee",
                        column: x => x.AssignedBy,
                        principalTable: "HR_EMPLOYEE",
                        principalColumn: "EmployeeId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_WORK_ITEM_ASSIGNMENT_Employee",
                        column: x => x.EmployeeId,
                        principalTable: "HR_EMPLOYEE",
                        principalColumn: "EmployeeId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_WORK_ITEM_ASSIGNMENT_ReasonItem",
                        column: x => x.ReasonItemId,
                        principalTable: "REASON_ITEM",
                        principalColumn: "ReasonItemId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_WORK_ITEM_ASSIGNMENT_Team",
                        column: x => x.TeamId,
                        principalTable: "TEAM",
                        principalColumn: "TeamId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_WORK_ITEM_ASSIGNMENT_WorkItem",
                        column: x => x.WorkItemId,
                        principalTable: "WORK_ITEM",
                        principalColumn: "WorkItemId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "WORK_ITEM_COMMENT",
                columns: table => new
                {
                    CommentId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    WorkItemId = table.Column<long>(type: "bigint", nullable: false),
                    AuthorUserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Body = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Visibility = table.Column<byte>(type: "tinyint", nullable: false),
                    CommentType = table.Column<byte>(type: "tinyint", nullable: false),
                    EditedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "(sysutcdatetime())"),
                    CreatedBy = table.Column<int>(type: "int", nullable: true),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    UpdatedBy = table.Column<int>(type: "int", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_WORK_ITEM_COMMENT", x => x.CommentId);
                    table.ForeignKey(
                        name: "FK_WORK_ITEM_COMMENT_Author",
                        column: x => x.AuthorUserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_WORK_ITEM_COMMENT_WorkItem",
                        column: x => x.WorkItemId,
                        principalTable: "WORK_ITEM",
                        principalColumn: "WorkItemId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "WORK_ITEM_EVENT",
                columns: table => new
                {
                    EventId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    WorkItemId = table.Column<long>(type: "bigint", nullable: false),
                    EventType = table.Column<string>(type: "varchar(40)", unicode: false, maxLength: 40, nullable: false),
                    ActorUserId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    OccurredAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    Reason = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    DataJson = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "(sysutcdatetime())"),
                    CreatedBy = table.Column<int>(type: "int", nullable: true),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    UpdatedBy = table.Column<int>(type: "int", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_WORK_ITEM_EVENT", x => x.EventId);
                    table.ForeignKey(
                        name: "FK_WORK_ITEM_EVENT_ActorUser",
                        column: x => x.ActorUserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_WORK_ITEM_EVENT_WorkItem",
                        column: x => x.WorkItemId,
                        principalTable: "WORK_ITEM",
                        principalColumn: "WorkItemId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "WORK_ITEM_LINK",
                columns: table => new
                {
                    FromWorkItemId = table.Column<long>(type: "bigint", nullable: false),
                    ToWorkItemId = table.Column<long>(type: "bigint", nullable: false),
                    LinkType = table.Column<byte>(type: "tinyint", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "(sysutcdatetime())"),
                    CreatedBy = table.Column<int>(type: "int", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    UpdatedBy = table.Column<int>(type: "int", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_WORK_ITEM_LINK", x => new { x.FromWorkItemId, x.ToWorkItemId, x.LinkType });
                    table.ForeignKey(
                        name: "FK_WORK_ITEM_LINK_CreatedByEmployee",
                        column: x => x.CreatedBy,
                        principalTable: "HR_EMPLOYEE",
                        principalColumn: "EmployeeId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_WORK_ITEM_LINK_FromWorkItem",
                        column: x => x.FromWorkItemId,
                        principalTable: "WORK_ITEM",
                        principalColumn: "WorkItemId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_WORK_ITEM_LINK_ToWorkItem",
                        column: x => x.ToWorkItemId,
                        principalTable: "WORK_ITEM",
                        principalColumn: "WorkItemId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "WORK_ITEM_STATUS_HISTORY",
                columns: table => new
                {
                    StatusHistoryId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    WorkItemId = table.Column<long>(type: "bigint", nullable: false),
                    StatusId = table.Column<int>(type: "int", nullable: false),
                    StatusCategoryId = table.Column<byte>(type: "tinyint", nullable: false),
                    EnteredAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    ExitedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    EnteredBy = table.Column<int>(type: "int", nullable: true),
                    ReasonItemId = table.Column<int>(type: "int", nullable: true),
                    Reason = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    DurationSeconds = table.Column<int>(type: "int", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "(sysutcdatetime())"),
                    CreatedBy = table.Column<int>(type: "int", nullable: true),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    UpdatedBy = table.Column<int>(type: "int", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_WORK_ITEM_STATUS_HISTORY", x => x.StatusHistoryId);
                    table.ForeignKey(
                        name: "FK_WORK_ITEM_STATUS_HISTORY_EnteredByEmployee",
                        column: x => x.EnteredBy,
                        principalTable: "HR_EMPLOYEE",
                        principalColumn: "EmployeeId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_WORK_ITEM_STATUS_HISTORY_ReasonItem",
                        column: x => x.ReasonItemId,
                        principalTable: "REASON_ITEM",
                        principalColumn: "ReasonItemId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_WORK_ITEM_STATUS_HISTORY_Status",
                        column: x => x.StatusId,
                        principalTable: "WORKFLOW_STATUS",
                        principalColumn: "StatusId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_WORK_ITEM_STATUS_HISTORY_StatusCategory",
                        column: x => x.StatusCategoryId,
                        principalTable: "LKP_STATUS_CATEGORY",
                        principalColumn: "StatusCategoryId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_WORK_ITEM_STATUS_HISTORY_WorkItem",
                        column: x => x.WorkItemId,
                        principalTable: "WORK_ITEM",
                        principalColumn: "WorkItemId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "WORK_ITEM_WATCHER",
                columns: table => new
                {
                    WorkItemId = table.Column<long>(type: "bigint", nullable: false),
                    UserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    AddedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "(sysutcdatetime())"),
                    CreatedBy = table.Column<int>(type: "int", nullable: true),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    UpdatedBy = table.Column<int>(type: "int", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_WORK_ITEM_WATCHER", x => new { x.WorkItemId, x.UserId });
                    table.ForeignKey(
                        name: "FK_WORK_ITEM_WATCHER_User",
                        column: x => x.UserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_WORK_ITEM_WATCHER_WorkItem",
                        column: x => x.WorkItemId,
                        principalTable: "WORK_ITEM",
                        principalColumn: "WorkItemId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "WORK_ITEM_WORK_DONE",
                columns: table => new
                {
                    WorkDoneId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    WorkItemId = table.Column<long>(type: "bigint", nullable: false),
                    Description = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: false),
                    DoneBy = table.Column<int>(type: "int", nullable: false),
                    DoneAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "(sysutcdatetime())"),
                    CreatedBy = table.Column<int>(type: "int", nullable: true),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    UpdatedBy = table.Column<int>(type: "int", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_WORK_ITEM_WORK_DONE", x => x.WorkDoneId);
                    table.ForeignKey(
                        name: "FK_WORK_ITEM_WORK_DONE_DoneByEmployee",
                        column: x => x.DoneBy,
                        principalTable: "HR_EMPLOYEE",
                        principalColumn: "EmployeeId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_WORK_ITEM_WORK_DONE_WorkItem",
                        column: x => x.WorkItemId,
                        principalTable: "WORK_ITEM",
                        principalColumn: "WorkItemId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "APPROVAL_REQUEST",
                columns: table => new
                {
                    ApprovalRequestId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    WorkItemId = table.Column<long>(type: "bigint", nullable: false),
                    TransitionId = table.Column<int>(type: "int", nullable: false),
                    StepNo = table.Column<int>(type: "int", nullable: false),
                    ApproverEmployeeId = table.Column<int>(type: "int", nullable: false),
                    Decision = table.Column<byte>(type: "tinyint", nullable: false),
                    DecidedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    Comment = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "(sysutcdatetime())"),
                    CreatedBy = table.Column<int>(type: "int", nullable: true),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    UpdatedBy = table.Column<int>(type: "int", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_APPROVAL_REQUEST", x => x.ApprovalRequestId);
                    table.ForeignKey(
                        name: "FK_APPROVAL_REQUEST_Approver",
                        column: x => x.ApproverEmployeeId,
                        principalTable: "HR_EMPLOYEE",
                        principalColumn: "EmployeeId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_APPROVAL_REQUEST_Transition",
                        column: x => x.TransitionId,
                        principalTable: "WORKFLOW_TRANSITION",
                        principalColumn: "TransitionId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_APPROVAL_REQUEST_WorkItem",
                        column: x => x.WorkItemId,
                        principalTable: "WORK_ITEM",
                        principalColumn: "WorkItemId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "USER_NOTIFICATION",
                columns: table => new
                {
                    UserNotificationId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    UserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    OutboxId = table.Column<long>(type: "bigint", nullable: false),
                    WorkItemId = table.Column<long>(type: "bigint", nullable: true),
                    PageKey = table.Column<string>(type: "varchar(50)", unicode: false, maxLength: 50, nullable: true),
                    RecordId = table.Column<long>(type: "bigint", nullable: true),
                    Title = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Body = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "(sysutcdatetime())"),
                    ReadAt = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_USER_NOTIFICATION", x => x.UserNotificationId);
                    table.ForeignKey(
                        name: "FK_USER_NOTIFICATION_OutboxMessage",
                        column: x => x.OutboxId,
                        principalTable: "OUTBOX_MESSAGE",
                        principalColumn: "OutboxId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_USER_NOTIFICATION_User",
                        column: x => x.UserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_USER_NOTIFICATION_WorkItem",
                        column: x => x.WorkItemId,
                        principalTable: "WORK_ITEM",
                        principalColumn: "WorkItemId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "PROJECT",
                columns: table => new
                {
                    WorkItemId = table.Column<long>(type: "bigint", nullable: false),
                    ItemKind = table.Column<byte>(type: "tinyint", nullable: false),
                    ProjectTypeId = table.Column<int>(type: "int", nullable: false),
                    OwnerDepartmentId = table.Column<int>(type: "int", nullable: false),
                    ProjectManagerEmployeeId = table.Column<int>(type: "int", nullable: false),
                    SourceTicketId = table.Column<long>(type: "bigint", nullable: true),
                    ServiceRecipientId = table.Column<int>(type: "int", nullable: true),
                    PlannedStart = table.Column<DateOnly>(type: "date", nullable: false),
                    PlannedEnd = table.Column<DateOnly>(type: "date", nullable: false),
                    ActualStart = table.Column<DateOnly>(type: "date", nullable: true),
                    ActualEnd = table.Column<DateOnly>(type: "date", nullable: true),
                    ProgressPercent = table.Column<decimal>(type: "decimal(5,2)", precision: 5, scale: 2, nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "(sysutcdatetime())"),
                    CreatedBy = table.Column<int>(type: "int", nullable: true),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    UpdatedBy = table.Column<int>(type: "int", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PROJECT", x => x.WorkItemId);
                    table.CheckConstraint("CK_PROJECT_ItemKind", "[ItemKind] = 3");
                    table.ForeignKey(
                        name: "FK_PROJECT_OwnerDepartment",
                        column: x => x.OwnerDepartmentId,
                        principalTable: "HR_DEPARTMENT",
                        principalColumn: "DepartmentId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_PROJECT_ProjectManager",
                        column: x => x.ProjectManagerEmployeeId,
                        principalTable: "HR_EMPLOYEE",
                        principalColumn: "EmployeeId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_PROJECT_ProjectType",
                        column: x => x.ProjectTypeId,
                        principalTable: "PROJECT_TYPE",
                        principalColumn: "ProjectTypeId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_PROJECT_ServiceRecipient",
                        column: x => x.ServiceRecipientId,
                        principalTable: "SERVICE_RECIPIENT",
                        principalColumn: "ServiceRecipientId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_PROJECT_SourceTicket",
                        column: x => x.SourceTicketId,
                        principalTable: "TICKET",
                        principalColumn: "WorkItemId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_PROJECT_WorkItem",
                        columns: x => new { x.WorkItemId, x.ItemKind },
                        principalTable: "WORK_ITEM",
                        principalColumns: new[] { "WorkItemId", "ItemKind" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "TICKET_EVALUATION",
                columns: table => new
                {
                    TicketEvaluationId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    TicketId = table.Column<long>(type: "bigint", nullable: false),
                    Stars = table.Column<byte>(type: "tinyint", nullable: false),
                    ReasonItemId = table.Column<int>(type: "int", nullable: true),
                    Comment = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    EvaluatorEmployeeId = table.Column<int>(type: "int", nullable: false),
                    EvaluatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "(sysutcdatetime())"),
                    CreatedBy = table.Column<int>(type: "int", nullable: true),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    UpdatedBy = table.Column<int>(type: "int", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TICKET_EVALUATION", x => x.TicketEvaluationId);
                    table.CheckConstraint("CK_TICKET_EVALUATION_Stars", "[Stars] BETWEEN 1 AND 5");
                    table.ForeignKey(
                        name: "FK_TICKET_EVALUATION_Evaluator",
                        column: x => x.EvaluatorEmployeeId,
                        principalTable: "HR_EMPLOYEE",
                        principalColumn: "EmployeeId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_TICKET_EVALUATION_ReasonItem",
                        column: x => x.ReasonItemId,
                        principalTable: "REASON_ITEM",
                        principalColumn: "ReasonItemId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_TICKET_EVALUATION_Ticket",
                        column: x => x.TicketId,
                        principalTable: "TICKET",
                        principalColumn: "WorkItemId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "TICKET_SLA",
                columns: table => new
                {
                    TicketId = table.Column<long>(type: "bigint", nullable: false),
                    SlaPolicyId = table.Column<int>(type: "int", nullable: false),
                    CalendarId = table.Column<int>(type: "int", nullable: false),
                    ResponseDueAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    ResolutionDueAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    PausedMinutes = table.Column<int>(type: "int", nullable: false),
                    ResponseBreached = table.Column<bool>(type: "bit", nullable: false),
                    ResolutionBreached = table.Column<bool>(type: "bit", nullable: false),
                    StoppedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    StopReason = table.Column<byte>(type: "tinyint", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "(sysutcdatetime())"),
                    CreatedBy = table.Column<int>(type: "int", nullable: true),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    UpdatedBy = table.Column<int>(type: "int", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TICKET_SLA", x => x.TicketId);
                    table.ForeignKey(
                        name: "FK_TICKET_SLA_Calendar",
                        column: x => x.CalendarId,
                        principalTable: "SLA_CALENDAR",
                        principalColumn: "CalendarId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_TICKET_SLA_SlaPolicy",
                        column: x => x.SlaPolicyId,
                        principalTable: "SLA_POLICY",
                        principalColumn: "SlaPolicyId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_TICKET_SLA_Ticket",
                        column: x => x.TicketId,
                        principalTable: "TICKET",
                        principalColumn: "WorkItemId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "WORK_ITEM_ATTACHMENT",
                columns: table => new
                {
                    AttachmentId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    WorkItemId = table.Column<long>(type: "bigint", nullable: false),
                    CommentId = table.Column<long>(type: "bigint", nullable: true),
                    DocumentId = table.Column<long>(type: "bigint", nullable: false),
                    UploadedBy = table.Column<int>(type: "int", nullable: false),
                    UploadedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "(sysutcdatetime())"),
                    CreatedBy = table.Column<int>(type: "int", nullable: true),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    UpdatedBy = table.Column<int>(type: "int", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_WORK_ITEM_ATTACHMENT", x => x.AttachmentId);
                    table.ForeignKey(
                        name: "FK_WORK_ITEM_ATTACHMENT_Comment",
                        column: x => x.CommentId,
                        principalTable: "WORK_ITEM_COMMENT",
                        principalColumn: "CommentId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_WORK_ITEM_ATTACHMENT_Document",
                        column: x => x.DocumentId,
                        principalTable: "DOCUMENT",
                        principalColumn: "DocumentId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_WORK_ITEM_ATTACHMENT_UploadedByEmployee",
                        column: x => x.UploadedBy,
                        principalTable: "HR_EMPLOYEE",
                        principalColumn: "EmployeeId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_WORK_ITEM_ATTACHMENT_WorkItem",
                        column: x => x.WorkItemId,
                        principalTable: "WORK_ITEM",
                        principalColumn: "WorkItemId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "PROJECT_MEMBER",
                columns: table => new
                {
                    ProjectMemberId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ProjectId = table.Column<long>(type: "bigint", nullable: false),
                    EmployeeId = table.Column<int>(type: "int", nullable: false),
                    Role = table.Column<byte>(type: "tinyint", nullable: false),
                    ValidFrom = table.Column<DateTime>(type: "datetime2", nullable: false),
                    ValidTo = table.Column<DateTime>(type: "datetime2", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "(sysutcdatetime())"),
                    CreatedBy = table.Column<int>(type: "int", nullable: true),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    UpdatedBy = table.Column<int>(type: "int", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PROJECT_MEMBER", x => x.ProjectMemberId);
                    table.ForeignKey(
                        name: "FK_PROJECT_MEMBER_Employee",
                        column: x => x.EmployeeId,
                        principalTable: "HR_EMPLOYEE",
                        principalColumn: "EmployeeId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_PROJECT_MEMBER_Project",
                        column: x => x.ProjectId,
                        principalTable: "PROJECT",
                        principalColumn: "WorkItemId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "PROJECT_PARTICIPANT",
                columns: table => new
                {
                    ProjectParticipantId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ProjectId = table.Column<long>(type: "bigint", nullable: false),
                    DepartmentId = table.Column<int>(type: "int", nullable: false),
                    TeamId = table.Column<int>(type: "int", nullable: true),
                    ParticipationRole = table.Column<byte>(type: "tinyint", nullable: false),
                    AddedBy = table.Column<int>(type: "int", nullable: false),
                    AddedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    RemovedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "(sysutcdatetime())"),
                    CreatedBy = table.Column<int>(type: "int", nullable: true),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    UpdatedBy = table.Column<int>(type: "int", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PROJECT_PARTICIPANT", x => x.ProjectParticipantId);
                    table.ForeignKey(
                        name: "FK_PROJECT_PARTICIPANT_AddedByEmployee",
                        column: x => x.AddedBy,
                        principalTable: "HR_EMPLOYEE",
                        principalColumn: "EmployeeId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_PROJECT_PARTICIPANT_Department",
                        column: x => x.DepartmentId,
                        principalTable: "HR_DEPARTMENT",
                        principalColumn: "DepartmentId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_PROJECT_PARTICIPANT_Project",
                        column: x => x.ProjectId,
                        principalTable: "PROJECT",
                        principalColumn: "WorkItemId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_PROJECT_PARTICIPANT_Team",
                        column: x => x.TeamId,
                        principalTable: "TEAM",
                        principalColumn: "TeamId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "TASK",
                columns: table => new
                {
                    WorkItemId = table.Column<long>(type: "bigint", nullable: false),
                    ItemKind = table.Column<byte>(type: "tinyint", nullable: false),
                    TicketId = table.Column<long>(type: "bigint", nullable: true),
                    ProjectId = table.Column<long>(type: "bigint", nullable: true),
                    TeamId = table.Column<int>(type: "int", nullable: true),
                    AssigneeEmployeeId = table.Column<int>(type: "int", nullable: true),
                    IsMandatory = table.Column<bool>(type: "bit", nullable: false),
                    StartDate = table.Column<DateOnly>(type: "date", nullable: true),
                    DueDate = table.Column<DateOnly>(type: "date", nullable: true),
                    EstimatedHours = table.Column<decimal>(type: "decimal(6,2)", precision: 6, scale: 2, nullable: true),
                    CompletedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    SortOrder = table.Column<int>(type: "int", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "(sysutcdatetime())"),
                    CreatedBy = table.Column<int>(type: "int", nullable: true),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    UpdatedBy = table.Column<int>(type: "int", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TASK", x => x.WorkItemId);
                    table.CheckConstraint("CK_TASK_ItemKind", "[ItemKind] = 2");
                    table.ForeignKey(
                        name: "FK_TASK_Assignee",
                        column: x => x.AssigneeEmployeeId,
                        principalTable: "HR_EMPLOYEE",
                        principalColumn: "EmployeeId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_TASK_Project",
                        column: x => x.ProjectId,
                        principalTable: "PROJECT",
                        principalColumn: "WorkItemId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_TASK_Team",
                        column: x => x.TeamId,
                        principalTable: "TEAM",
                        principalColumn: "TeamId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_TASK_Ticket",
                        column: x => x.TicketId,
                        principalTable: "TICKET",
                        principalColumn: "WorkItemId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_TASK_WorkItem",
                        columns: x => new { x.WorkItemId, x.ItemKind },
                        principalTable: "WORK_ITEM",
                        principalColumns: new[] { "WorkItemId", "ItemKind" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "TASK_DEPENDENCY",
                columns: table => new
                {
                    PredecessorTaskId = table.Column<long>(type: "bigint", nullable: false),
                    SuccessorTaskId = table.Column<long>(type: "bigint", nullable: false),
                    DependencyType = table.Column<byte>(type: "tinyint", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "(sysutcdatetime())"),
                    CreatedBy = table.Column<int>(type: "int", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    UpdatedBy = table.Column<int>(type: "int", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TASK_DEPENDENCY", x => new { x.PredecessorTaskId, x.SuccessorTaskId });
                    table.CheckConstraint("CK_TASK_DEPENDENCY_NotItself", "[PredecessorTaskId] <> [SuccessorTaskId]");
                    table.ForeignKey(
                        name: "FK_TASK_DEPENDENCY_CreatedByEmployee",
                        column: x => x.CreatedBy,
                        principalTable: "HR_EMPLOYEE",
                        principalColumn: "EmployeeId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_TASK_DEPENDENCY_PredecessorTask",
                        column: x => x.PredecessorTaskId,
                        principalTable: "TASK",
                        principalColumn: "WorkItemId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_TASK_DEPENDENCY_SuccessorTask",
                        column: x => x.SuccessorTaskId,
                        principalTable: "TASK",
                        principalColumn: "WorkItemId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.InsertData(
                table: "AspNetRoles",
                columns: new[] { "Id", "ConcurrencyStamp", "Name", "NormalizedName" },
                values: new object[,]
                {
                    { new Guid("2078ed8a-95a1-4d8b-a96b-742a35ca13fe"), "role-3", "Employee", "EMPLOYEE" },
                    { new Guid("a6f849b0-52f1-452f-8575-1def8b71286d"), "role-2", "HrAdmin", "HRADMIN" },
                    { new Guid("b59c3926-d7ae-4dc3-a27d-2c6e68908af1"), "role-1", "SystemAdmin", "SYSTEMADMIN" }
                });

            migrationBuilder.InsertData(
                table: "LKP_PRIORITY_LEVEL",
                columns: new[] { "PriorityLevelId", "Code", "CreatedBy", "Rank", "UpdatedAt", "UpdatedBy" },
                values: new object[,]
                {
                    { (byte)1, "CRITICAL", null, (byte)1, null, null },
                    { (byte)2, "HIGH", null, (byte)2, null, null },
                    { (byte)3, "NORMAL", null, (byte)3, null, null },
                    { (byte)4, "LOW", null, (byte)4, null, null }
                });

            migrationBuilder.InsertData(
                table: "LKP_STATUS_CATEGORY",
                columns: new[] { "StatusCategoryId", "Code", "CountsAsOpen", "CreatedBy", "IsTerminal", "UpdatedAt", "UpdatedBy" },
                values: new object[,]
                {
                    { (byte)1, "NEW", true, null, false, null, null },
                    { (byte)2, "OPEN", true, null, false, null, null },
                    { (byte)3, "IN_PROGRESS", true, null, false, null, null },
                    { (byte)4, "ON_HOLD", true, null, false, null, null },
                    { (byte)5, "RESOLVED", true, null, false, null, null },
                    { (byte)6, "CLOSED", false, null, true, null, null },
                    { (byte)7, "CANCELLED", false, null, true, null, null }
                });

            migrationBuilder.InsertData(
                table: "LKP_TEAM_ROLE",
                columns: new[] { "TeamRoleId", "Code", "CreatedBy", "NameEn", "UpdatedAt", "UpdatedBy" },
                values: new object[,]
                {
                    { (byte)1, "MEMBER", null, "Member", null, null },
                    { (byte)2, "KEY_PERSON", null, "Key Person", null, null }
                });

            migrationBuilder.CreateIndex(
                name: "IX_APPROVAL_REQUEST_ApproverEmployeeId",
                table: "APPROVAL_REQUEST",
                column: "ApproverEmployeeId");

            migrationBuilder.CreateIndex(
                name: "IX_APPROVAL_REQUEST_TransitionId",
                table: "APPROVAL_REQUEST",
                column: "TransitionId");

            migrationBuilder.CreateIndex(
                name: "IX_APPROVAL_REQUEST_WorkItemId",
                table: "APPROVAL_REQUEST",
                column: "WorkItemId");

            migrationBuilder.CreateIndex(
                name: "IX_AspNetRoleClaims_RoleId",
                table: "AspNetRoleClaims",
                column: "RoleId");

            migrationBuilder.CreateIndex(
                name: "RoleNameIndex",
                table: "AspNetRoles",
                column: "NormalizedName",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_AspNetUserClaims_UserId",
                table: "AspNetUserClaims",
                column: "UserId");

            migrationBuilder.CreateIndex(
                name: "IX_AspNetUserLogins_UserId",
                table: "AspNetUserLogins",
                column: "UserId");

            migrationBuilder.CreateIndex(
                name: "IX_AspNetUserRoles_RoleId",
                table: "AspNetUserRoles",
                column: "RoleId");

            migrationBuilder.CreateIndex(
                name: "EmailIndex",
                table: "AspNetUsers",
                column: "NormalizedEmail");

            migrationBuilder.CreateIndex(
                name: "UserNameIndex",
                table: "AspNetUsers",
                column: "NormalizedUserName",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_DOMAIN_PRIORITY_PriorityLevelId",
                table: "DOMAIN_PRIORITY",
                column: "PriorityLevelId");

            migrationBuilder.CreateIndex(
                name: "UQ_DOMAIN_PRIORITY_Domain_Level",
                table: "DOMAIN_PRIORITY",
                columns: new[] { "WorkDomainId", "PriorityLevelId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "UX_DOMAIN_PRIORITY_OneDefault",
                table: "DOMAIN_PRIORITY",
                column: "WorkDomainId",
                unique: true,
                filter: "[IsDefault] = 1");

            migrationBuilder.CreateIndex(
                name: "IX_HR_BRANCH_CompanyId",
                table: "HR_BRANCH",
                column: "CompanyId");

            migrationBuilder.CreateIndex(
                name: "IX_HR_COMPANY_ParentCompanyId",
                table: "HR_COMPANY",
                column: "ParentCompanyId");

            migrationBuilder.CreateIndex(
                name: "UQ_HR_COMPANY_Code",
                table: "HR_COMPANY",
                column: "Code",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_HR_DEPARTMENT_BranchId",
                table: "HR_DEPARTMENT",
                column: "BranchId");

            migrationBuilder.CreateIndex(
                name: "IX_HR_DEPARTMENT_DepartmentTypeId",
                table: "HR_DEPARTMENT",
                column: "DepartmentTypeId");

            migrationBuilder.CreateIndex(
                name: "UQ_HR_DEPARTMENT_Company_Code",
                table: "HR_DEPARTMENT",
                columns: new[] { "CompanyId", "Code" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_HR_DEPARTMENT_ROLE_EmployeeId",
                table: "HR_DEPARTMENT_ROLE",
                column: "EmployeeId");

            migrationBuilder.CreateIndex(
                name: "UX_HR_DEPARTMENT_ROLE_OneManager",
                table: "HR_DEPARTMENT_ROLE",
                column: "DepartmentId",
                unique: true,
                filter: "[IsManager] = 1 AND [ValidTo] IS NULL");

            migrationBuilder.CreateIndex(
                name: "IX_HR_EMPLOYEE_CompanyId",
                table: "HR_EMPLOYEE",
                column: "CompanyId");

            migrationBuilder.CreateIndex(
                name: "IX_HR_EMPLOYEE_DepartmentId",
                table: "HR_EMPLOYEE",
                column: "DepartmentId");

            migrationBuilder.CreateIndex(
                name: "IX_HR_EMPLOYEE_JobTitleId",
                table: "HR_EMPLOYEE",
                column: "JobTitleId");

            migrationBuilder.CreateIndex(
                name: "IX_HR_EMPLOYEE_ManagerEmployeeId",
                table: "HR_EMPLOYEE",
                column: "ManagerEmployeeId");

            migrationBuilder.CreateIndex(
                name: "UQ_HR_EMPLOYEE_EmployeeCode",
                table: "HR_EMPLOYEE",
                column: "EmployeeCode",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "UQ_HR_EMPLOYEE_Id_CompanyId",
                table: "HR_EMPLOYEE",
                columns: new[] { "EmployeeId", "CompanyId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "UQ_HR_EMPLOYEE_Id_PositionLevel",
                table: "HR_EMPLOYEE",
                columns: new[] { "EmployeeId", "PositionLevel" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "UX_HR_EMPLOYEE_OneOwnerPerCompany",
                table: "HR_EMPLOYEE",
                column: "CompanyId",
                unique: true,
                filter: "[PositionLevel] = 1 AND [IsActive] = 1");

            migrationBuilder.CreateIndex(
                name: "UX_HR_EMPLOYEE_UserId",
                table: "HR_EMPLOYEE",
                column: "UserId",
                unique: true,
                filter: "[UserId] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "UQ_HR_JOB_TITLE_Id_PositionLevel",
                table: "HR_JOB_TITLE",
                columns: new[] { "JobTitleId", "PositionLevel" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "UQ_LKP_PRIORITY_LEVEL_Code",
                table: "LKP_PRIORITY_LEVEL",
                column: "Code",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "UQ_LKP_STATUS_CATEGORY_Code",
                table: "LKP_STATUS_CATEGORY",
                column: "Code",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "UQ_LKP_TEAM_ROLE_Code",
                table: "LKP_TEAM_ROLE",
                column: "Code",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_NOTIFICATION_RULE_WorkDomainId",
                table: "NOTIFICATION_RULE",
                column: "WorkDomainId");

            migrationBuilder.CreateIndex(
                name: "IX_OUTBOX_MESSAGE_NotSent",
                table: "OUTBOX_MESSAGE",
                column: "ProcessedAt",
                filter: "[ProcessedAt] IS NULL");

            migrationBuilder.CreateIndex(
                name: "IX_OUTBOX_MESSAGE_WorkItemId",
                table: "OUTBOX_MESSAGE",
                column: "WorkItemId");

            migrationBuilder.CreateIndex(
                name: "IX_PROJECT_OwnerDepartmentId",
                table: "PROJECT",
                column: "OwnerDepartmentId");

            migrationBuilder.CreateIndex(
                name: "IX_PROJECT_ProjectManagerEmployeeId",
                table: "PROJECT",
                column: "ProjectManagerEmployeeId");

            migrationBuilder.CreateIndex(
                name: "IX_PROJECT_ProjectTypeId",
                table: "PROJECT",
                column: "ProjectTypeId");

            migrationBuilder.CreateIndex(
                name: "IX_PROJECT_ServiceRecipientId",
                table: "PROJECT",
                column: "ServiceRecipientId");

            migrationBuilder.CreateIndex(
                name: "IX_PROJECT_WorkItemId_ItemKind",
                table: "PROJECT",
                columns: new[] { "WorkItemId", "ItemKind" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "UX_PROJECT_SourceTicketId",
                table: "PROJECT",
                column: "SourceTicketId",
                unique: true,
                filter: "[SourceTicketId] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_PROJECT_MEMBER_EmployeeId",
                table: "PROJECT_MEMBER",
                column: "EmployeeId");

            migrationBuilder.CreateIndex(
                name: "IX_PROJECT_MEMBER_ProjectId",
                table: "PROJECT_MEMBER",
                column: "ProjectId");

            migrationBuilder.CreateIndex(
                name: "IX_PROJECT_PARTICIPANT_AddedBy",
                table: "PROJECT_PARTICIPANT",
                column: "AddedBy");

            migrationBuilder.CreateIndex(
                name: "IX_PROJECT_PARTICIPANT_DepartmentId",
                table: "PROJECT_PARTICIPANT",
                column: "DepartmentId");

            migrationBuilder.CreateIndex(
                name: "IX_PROJECT_PARTICIPANT_TeamId",
                table: "PROJECT_PARTICIPANT",
                column: "TeamId");

            migrationBuilder.CreateIndex(
                name: "UX_PROJECT_PARTICIPANT_OneCurrentRow",
                table: "PROJECT_PARTICIPANT",
                columns: new[] { "ProjectId", "DepartmentId", "TeamId" },
                unique: true,
                filter: "[RemovedAt] IS NULL");

            migrationBuilder.CreateIndex(
                name: "UX_PROJECT_PARTICIPANT_OneOwner",
                table: "PROJECT_PARTICIPANT",
                column: "ProjectId",
                unique: true,
                filter: "[RemovedAt] IS NULL AND [ParticipationRole] = 1");

            migrationBuilder.CreateIndex(
                name: "IX_PROJECT_TYPE_WorkDomainId",
                table: "PROJECT_TYPE",
                column: "WorkDomainId");

            migrationBuilder.CreateIndex(
                name: "IX_REASON_ITEM_ReasonListId",
                table: "REASON_ITEM",
                column: "ReasonListId");

            migrationBuilder.CreateIndex(
                name: "IX_REASON_LIST_WorkDomainId",
                table: "REASON_LIST",
                column: "WorkDomainId");

            migrationBuilder.CreateIndex(
                name: "IX_RefreshToken_UserId",
                table: "RefreshToken",
                column: "UserId");

            migrationBuilder.CreateIndex(
                name: "UQ_RefreshToken_TokenHash",
                table: "RefreshToken",
                column: "TokenHash",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_SERVICE_AGREEMENT_CalendarId",
                table: "SERVICE_AGREEMENT",
                column: "CalendarId");

            migrationBuilder.CreateIndex(
                name: "IX_SERVICE_AGREEMENT_ServiceRecipientId",
                table: "SERVICE_AGREEMENT",
                column: "ServiceRecipientId");

            migrationBuilder.CreateIndex(
                name: "IX_SERVICE_AGREEMENT_SlaPolicyId_WorkDomainId",
                table: "SERVICE_AGREEMENT",
                columns: new[] { "SlaPolicyId", "WorkDomainId" });

            migrationBuilder.CreateIndex(
                name: "UX_SERVICE_AGREEMENT_OneOpenEnded",
                table: "SERVICE_AGREEMENT",
                columns: new[] { "WorkDomainId", "ServiceRecipientId" },
                unique: true,
                filter: "[ValidTo] IS NULL");

            migrationBuilder.CreateIndex(
                name: "IX_SERVICE_AGREEMENT_RULE_AgreementId_WorkDomainId",
                table: "SERVICE_AGREEMENT_RULE",
                columns: new[] { "AgreementId", "WorkDomainId" });

            migrationBuilder.CreateIndex(
                name: "IX_SERVICE_AGREEMENT_RULE_CategoryId_WorkDomainId",
                table: "SERVICE_AGREEMENT_RULE",
                columns: new[] { "CategoryId", "WorkDomainId" });

            migrationBuilder.CreateIndex(
                name: "IX_SERVICE_AGREEMENT_RULE_DefaultTeamId",
                table: "SERVICE_AGREEMENT_RULE",
                column: "DefaultTeamId");

            migrationBuilder.CreateIndex(
                name: "IX_SERVICE_AGREEMENT_RULE_SlaPolicyId_WorkDomainId",
                table: "SERVICE_AGREEMENT_RULE",
                columns: new[] { "SlaPolicyId", "WorkDomainId" });

            migrationBuilder.CreateIndex(
                name: "IX_SERVICE_AGREEMENT_RULE_WorkDomainId",
                table: "SERVICE_AGREEMENT_RULE",
                column: "WorkDomainId");

            migrationBuilder.CreateIndex(
                name: "UQ_SERVICE_AGREEMENT_RULE_Agreement_Category",
                table: "SERVICE_AGREEMENT_RULE",
                columns: new[] { "AgreementId", "CategoryId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "UX_SERVICE_RECIPIENT_LinkedCompanyId",
                table: "SERVICE_RECIPIENT",
                column: "LinkedCompanyId",
                unique: true,
                filter: "[LinkedCompanyId] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_SLA_POLICY_WorkDomainId",
                table: "SLA_POLICY",
                column: "WorkDomainId");

            migrationBuilder.CreateIndex(
                name: "IX_SLA_TARGET_PriorityLevelId",
                table: "SLA_TARGET",
                column: "PriorityLevelId");

            migrationBuilder.CreateIndex(
                name: "UQ_SLA_TARGET_Policy_Level_Metric",
                table: "SLA_TARGET",
                columns: new[] { "SlaPolicyId", "PriorityLevelId", "Metric" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_TASK_AssigneeEmployeeId",
                table: "TASK",
                column: "AssigneeEmployeeId");

            migrationBuilder.CreateIndex(
                name: "IX_TASK_ProjectId",
                table: "TASK",
                column: "ProjectId");

            migrationBuilder.CreateIndex(
                name: "IX_TASK_TeamId",
                table: "TASK",
                column: "TeamId");

            migrationBuilder.CreateIndex(
                name: "IX_TASK_TicketId",
                table: "TASK",
                column: "TicketId");

            migrationBuilder.CreateIndex(
                name: "IX_TASK_WorkItemId_ItemKind",
                table: "TASK",
                columns: new[] { "WorkItemId", "ItemKind" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_TASK_DEPENDENCY_CreatedBy",
                table: "TASK_DEPENDENCY",
                column: "CreatedBy");

            migrationBuilder.CreateIndex(
                name: "IX_TASK_DEPENDENCY_SuccessorTaskId",
                table: "TASK_DEPENDENCY",
                column: "SuccessorTaskId");

            migrationBuilder.CreateIndex(
                name: "IX_TEAM_DeactivatedBy",
                table: "TEAM",
                column: "DeactivatedBy");

            migrationBuilder.CreateIndex(
                name: "UX_TEAM_ActiveName",
                table: "TEAM",
                columns: new[] { "DepartmentId", "NameEn" },
                unique: true,
                filter: "[IsActive] = 1");

            migrationBuilder.CreateIndex(
                name: "IX_TEAM_EVENT_ActorEmployeeId",
                table: "TEAM_EVENT",
                column: "ActorEmployeeId");

            migrationBuilder.CreateIndex(
                name: "IX_TEAM_EVENT_TeamId",
                table: "TEAM_EVENT",
                column: "TeamId");

            migrationBuilder.CreateIndex(
                name: "IX_TEAM_MEMBER_AddedBy",
                table: "TEAM_MEMBER",
                column: "AddedBy");

            migrationBuilder.CreateIndex(
                name: "IX_TEAM_MEMBER_EmployeeId",
                table: "TEAM_MEMBER",
                column: "EmployeeId");

            migrationBuilder.CreateIndex(
                name: "IX_TEAM_MEMBER_EndedBy",
                table: "TEAM_MEMBER",
                column: "EndedBy");

            migrationBuilder.CreateIndex(
                name: "IX_TEAM_MEMBER_Role",
                table: "TEAM_MEMBER",
                column: "Role");

            migrationBuilder.CreateIndex(
                name: "UX_TEAM_MEMBER_OneCurrentRow",
                table: "TEAM_MEMBER",
                columns: new[] { "TeamId", "EmployeeId" },
                unique: true,
                filter: "[ValidTo] IS NULL");

            migrationBuilder.CreateIndex(
                name: "UX_TEAM_MEMBER_OneKeyPerson",
                table: "TEAM_MEMBER",
                column: "TeamId",
                unique: true,
                filter: "[ValidTo] IS NULL AND [Role] = 2");

            migrationBuilder.CreateIndex(
                name: "IX_TICKET_AccountableEmployeeId",
                table: "TICKET",
                column: "AccountableEmployeeId");

            migrationBuilder.CreateIndex(
                name: "IX_TICKET_CategoryId_WorkDomainId",
                table: "TICKET",
                columns: new[] { "CategoryId", "WorkDomainId" });

            migrationBuilder.CreateIndex(
                name: "IX_TICKET_RequesterCompanyId",
                table: "TICKET",
                column: "RequesterCompanyId");

            migrationBuilder.CreateIndex(
                name: "IX_TICKET_RequesterDepartmentId",
                table: "TICKET",
                column: "RequesterDepartmentId");

            migrationBuilder.CreateIndex(
                name: "IX_TICKET_RequesterEmployeeId",
                table: "TICKET",
                column: "RequesterEmployeeId");

            migrationBuilder.CreateIndex(
                name: "IX_TICKET_ServiceRecipientId",
                table: "TICKET",
                column: "ServiceRecipientId");

            migrationBuilder.CreateIndex(
                name: "IX_TICKET_Team_Person",
                table: "TICKET",
                columns: new[] { "ResponsibleTeamId", "AccountableEmployeeId" });

            migrationBuilder.CreateIndex(
                name: "IX_TICKET_TicketTypeId_WorkDomainId",
                table: "TICKET",
                columns: new[] { "TicketTypeId", "WorkDomainId" });

            migrationBuilder.CreateIndex(
                name: "IX_TICKET_WorkDomainId",
                table: "TICKET",
                column: "WorkDomainId");

            migrationBuilder.CreateIndex(
                name: "IX_TICKET_WorkItemId_ItemKind_WorkDomainId",
                table: "TICKET",
                columns: new[] { "WorkItemId", "ItemKind", "WorkDomainId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_TICKET_EVALUATION_EvaluatorEmployeeId",
                table: "TICKET_EVALUATION",
                column: "EvaluatorEmployeeId");

            migrationBuilder.CreateIndex(
                name: "IX_TICKET_EVALUATION_ReasonItemId",
                table: "TICKET_EVALUATION",
                column: "ReasonItemId");

            migrationBuilder.CreateIndex(
                name: "UQ_TICKET_EVALUATION_TicketId",
                table: "TICKET_EVALUATION",
                column: "TicketId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_TICKET_SLA_CalendarId",
                table: "TICKET_SLA",
                column: "CalendarId");

            migrationBuilder.CreateIndex(
                name: "IX_TICKET_SLA_Running",
                table: "TICKET_SLA",
                column: "ResolutionDueAt",
                filter: "[StoppedAt] IS NULL");

            migrationBuilder.CreateIndex(
                name: "IX_TICKET_SLA_SlaPolicyId",
                table: "TICKET_SLA",
                column: "SlaPolicyId");

            migrationBuilder.CreateIndex(
                name: "IX_TICKET_TYPE_WorkDomainId",
                table: "TICKET_TYPE",
                column: "WorkDomainId");

            migrationBuilder.CreateIndex(
                name: "IX_USER_NOTIFICATION_User_Read",
                table: "USER_NOTIFICATION",
                columns: new[] { "UserId", "ReadAt" });

            migrationBuilder.CreateIndex(
                name: "IX_USER_NOTIFICATION_WorkItemId",
                table: "USER_NOTIFICATION",
                column: "WorkItemId");

            migrationBuilder.CreateIndex(
                name: "UQ_USER_NOTIFICATION_Outbox_User",
                table: "USER_NOTIFICATION",
                columns: new[] { "OutboxId", "UserId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_WORK_CATEGORY_DefaultPriorityId",
                table: "WORK_CATEGORY",
                column: "DefaultPriorityId");

            migrationBuilder.CreateIndex(
                name: "IX_WORK_CATEGORY_DefaultTeamId",
                table: "WORK_CATEGORY",
                column: "DefaultTeamId");

            migrationBuilder.CreateIndex(
                name: "IX_WORK_CATEGORY_ParentCategoryId",
                table: "WORK_CATEGORY",
                column: "ParentCategoryId");

            migrationBuilder.CreateIndex(
                name: "IX_WORK_CATEGORY_SlaPolicyId",
                table: "WORK_CATEGORY",
                column: "SlaPolicyId");

            migrationBuilder.CreateIndex(
                name: "IX_WORK_CATEGORY_WorkDomainId",
                table: "WORK_CATEGORY",
                column: "WorkDomainId");

            migrationBuilder.CreateIndex(
                name: "IX_WORK_DOMAIN_CalendarId",
                table: "WORK_DOMAIN",
                column: "CalendarId");

            migrationBuilder.CreateIndex(
                name: "IX_WORK_DOMAIN_CompanyId",
                table: "WORK_DOMAIN",
                column: "CompanyId");

            migrationBuilder.CreateIndex(
                name: "IX_WORK_DOMAIN_OwnerDepartmentId_CompanyId",
                table: "WORK_DOMAIN",
                columns: new[] { "OwnerDepartmentId", "CompanyId" });

            migrationBuilder.CreateIndex(
                name: "UQ_WORK_DOMAIN_Code",
                table: "WORK_DOMAIN",
                column: "Code",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "UQ_WORK_DOMAIN_OwnerDepartmentId",
                table: "WORK_DOMAIN",
                column: "OwnerDepartmentId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_WORK_DOMAIN_STAFF_EmployeeId",
                table: "WORK_DOMAIN_STAFF",
                column: "EmployeeId");

            migrationBuilder.CreateIndex(
                name: "UX_WORK_DOMAIN_STAFF_OneCurrentRole",
                table: "WORK_DOMAIN_STAFF",
                columns: new[] { "WorkDomainId", "EmployeeId", "Role" },
                unique: true,
                filter: "[ValidTo] IS NULL");

            migrationBuilder.CreateIndex(
                name: "IX_WORK_ITEM_Category_Domain",
                table: "WORK_ITEM",
                columns: new[] { "StatusCategoryId", "WorkDomainId" });

            migrationBuilder.CreateIndex(
                name: "IX_WORK_ITEM_CreatedByUserId",
                table: "WORK_ITEM",
                column: "CreatedByUserId");

            migrationBuilder.CreateIndex(
                name: "IX_WORK_ITEM_PriorityId_WorkDomainId",
                table: "WORK_ITEM",
                columns: new[] { "PriorityId", "WorkDomainId" });

            migrationBuilder.CreateIndex(
                name: "IX_WORK_ITEM_StatusId_StatusCategoryId_WorkDomainId_ItemKind",
                table: "WORK_ITEM",
                columns: new[] { "StatusId", "StatusCategoryId", "WorkDomainId", "ItemKind" });

            migrationBuilder.CreateIndex(
                name: "IX_WORK_ITEM_WorkDomainId",
                table: "WORK_ITEM",
                column: "WorkDomainId");

            migrationBuilder.CreateIndex(
                name: "UQ_WORK_ITEM_ReferenceNo",
                table: "WORK_ITEM",
                column: "ReferenceNo",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_WORK_ITEM_ASSIGNMENT_AssignedBy",
                table: "WORK_ITEM_ASSIGNMENT",
                column: "AssignedBy");

            migrationBuilder.CreateIndex(
                name: "IX_WORK_ITEM_ASSIGNMENT_EmployeeId",
                table: "WORK_ITEM_ASSIGNMENT",
                column: "EmployeeId");

            migrationBuilder.CreateIndex(
                name: "IX_WORK_ITEM_ASSIGNMENT_ReasonItemId",
                table: "WORK_ITEM_ASSIGNMENT",
                column: "ReasonItemId");

            migrationBuilder.CreateIndex(
                name: "IX_WORK_ITEM_ASSIGNMENT_TeamId",
                table: "WORK_ITEM_ASSIGNMENT",
                column: "TeamId");

            migrationBuilder.CreateIndex(
                name: "UX_WORK_ITEM_ASSIGNMENT_OneCurrentHolder",
                table: "WORK_ITEM_ASSIGNMENT",
                column: "WorkItemId",
                unique: true,
                filter: "[EndedAt] IS NULL");

            migrationBuilder.CreateIndex(
                name: "IX_WORK_ITEM_ATTACHMENT_CommentId",
                table: "WORK_ITEM_ATTACHMENT",
                column: "CommentId");

            migrationBuilder.CreateIndex(
                name: "IX_WORK_ITEM_ATTACHMENT_DocumentId",
                table: "WORK_ITEM_ATTACHMENT",
                column: "DocumentId");

            migrationBuilder.CreateIndex(
                name: "IX_WORK_ITEM_ATTACHMENT_UploadedBy",
                table: "WORK_ITEM_ATTACHMENT",
                column: "UploadedBy");

            migrationBuilder.CreateIndex(
                name: "IX_WORK_ITEM_ATTACHMENT_WorkItemId",
                table: "WORK_ITEM_ATTACHMENT",
                column: "WorkItemId");

            migrationBuilder.CreateIndex(
                name: "IX_WORK_ITEM_COMMENT_AuthorUserId",
                table: "WORK_ITEM_COMMENT",
                column: "AuthorUserId");

            migrationBuilder.CreateIndex(
                name: "IX_WORK_ITEM_COMMENT_WorkItemId",
                table: "WORK_ITEM_COMMENT",
                column: "WorkItemId");

            migrationBuilder.CreateIndex(
                name: "IX_WORK_ITEM_EVENT_ActorUserId",
                table: "WORK_ITEM_EVENT",
                column: "ActorUserId");

            migrationBuilder.CreateIndex(
                name: "IX_WORK_ITEM_EVENT_WorkItemId",
                table: "WORK_ITEM_EVENT",
                column: "WorkItemId");

            migrationBuilder.CreateIndex(
                name: "IX_WORK_ITEM_LINK_CreatedBy",
                table: "WORK_ITEM_LINK",
                column: "CreatedBy");

            migrationBuilder.CreateIndex(
                name: "IX_WORK_ITEM_LINK_ToWorkItemId",
                table: "WORK_ITEM_LINK",
                column: "ToWorkItemId");

            migrationBuilder.CreateIndex(
                name: "IX_WORK_ITEM_STATUS_HISTORY_EnteredBy",
                table: "WORK_ITEM_STATUS_HISTORY",
                column: "EnteredBy");

            migrationBuilder.CreateIndex(
                name: "IX_WORK_ITEM_STATUS_HISTORY_ReasonItemId",
                table: "WORK_ITEM_STATUS_HISTORY",
                column: "ReasonItemId");

            migrationBuilder.CreateIndex(
                name: "IX_WORK_ITEM_STATUS_HISTORY_StatusCategoryId",
                table: "WORK_ITEM_STATUS_HISTORY",
                column: "StatusCategoryId");

            migrationBuilder.CreateIndex(
                name: "IX_WORK_ITEM_STATUS_HISTORY_StatusId",
                table: "WORK_ITEM_STATUS_HISTORY",
                column: "StatusId");

            migrationBuilder.CreateIndex(
                name: "UX_WORK_ITEM_STATUS_HISTORY_OneCurrentStatus",
                table: "WORK_ITEM_STATUS_HISTORY",
                column: "WorkItemId",
                unique: true,
                filter: "[ExitedAt] IS NULL");

            migrationBuilder.CreateIndex(
                name: "IX_WORK_ITEM_WATCHER_UserId",
                table: "WORK_ITEM_WATCHER",
                column: "UserId");

            migrationBuilder.CreateIndex(
                name: "IX_WORK_ITEM_WORK_DONE_DoneBy",
                table: "WORK_ITEM_WORK_DONE",
                column: "DoneBy");

            migrationBuilder.CreateIndex(
                name: "IX_WORK_ITEM_WORK_DONE_WorkItemId",
                table: "WORK_ITEM_WORK_DONE",
                column: "WorkItemId");

            migrationBuilder.CreateIndex(
                name: "IX_WORKFLOW_STATUS_StatusCategoryId",
                table: "WORKFLOW_STATUS",
                column: "StatusCategoryId");

            migrationBuilder.CreateIndex(
                name: "UX_WORKFLOW_STATUS_OneInitial",
                table: "WORKFLOW_STATUS",
                columns: new[] { "WorkDomainId", "ItemKind" },
                unique: true,
                filter: "[IsInitial] = 1");

            migrationBuilder.CreateIndex(
                name: "IX_WORKFLOW_TRANSITION_ReasonListId",
                table: "WORKFLOW_TRANSITION",
                column: "ReasonListId");

            migrationBuilder.CreateIndex(
                name: "IX_WORKFLOW_TRANSITION_ToStatusId",
                table: "WORKFLOW_TRANSITION",
                column: "ToStatusId");

            migrationBuilder.CreateIndex(
                name: "UQ_WORKFLOW_TRANSITION_From_To_Action",
                table: "WORKFLOW_TRANSITION",
                columns: new[] { "FromStatusId", "ToStatusId", "ActionCode" },
                unique: true);

            migrationBuilder.AddReportingLineKeys();
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "APPROVAL_REQUEST");

            migrationBuilder.DropTable(
                name: "AspNetRoleClaims");

            migrationBuilder.DropTable(
                name: "AspNetUserClaims");

            migrationBuilder.DropTable(
                name: "AspNetUserLogins");

            migrationBuilder.DropTable(
                name: "AspNetUserRoles");

            migrationBuilder.DropTable(
                name: "AspNetUserTokens");

            migrationBuilder.DropTable(
                name: "HR_DEPARTMENT_ROLE");

            migrationBuilder.DropTable(
                name: "NOTIFICATION_RULE");

            migrationBuilder.DropTable(
                name: "NUMBER_SEQUENCE");

            migrationBuilder.DropTable(
                name: "PROJECT_MEMBER");

            migrationBuilder.DropTable(
                name: "PROJECT_PARTICIPANT");

            migrationBuilder.DropTable(
                name: "RefreshToken");

            migrationBuilder.DropTable(
                name: "SERVICE_AGREEMENT_RULE");

            migrationBuilder.DropTable(
                name: "SLA_CALENDAR_HOLIDAY");

            migrationBuilder.DropTable(
                name: "SLA_TARGET");

            migrationBuilder.DropTable(
                name: "TASK_DEPENDENCY");

            migrationBuilder.DropTable(
                name: "TEAM_EVENT");

            migrationBuilder.DropTable(
                name: "TEAM_MEMBER");

            migrationBuilder.DropTable(
                name: "TICKET_EVALUATION");

            migrationBuilder.DropTable(
                name: "TICKET_SLA");

            migrationBuilder.DropTable(
                name: "USER_NOTIFICATION");

            migrationBuilder.DropTable(
                name: "WORK_DOMAIN_STAFF");

            migrationBuilder.DropTable(
                name: "WORK_ITEM_ASSIGNMENT");

            migrationBuilder.DropTable(
                name: "WORK_ITEM_ATTACHMENT");

            migrationBuilder.DropTable(
                name: "WORK_ITEM_EVENT");

            migrationBuilder.DropTable(
                name: "WORK_ITEM_LINK");

            migrationBuilder.DropTable(
                name: "WORK_ITEM_STATUS_HISTORY");

            migrationBuilder.DropTable(
                name: "WORK_ITEM_WATCHER");

            migrationBuilder.DropTable(
                name: "WORK_ITEM_WORK_DONE");

            migrationBuilder.DropTable(
                name: "WORKFLOW_TRANSITION");

            migrationBuilder.DropTable(
                name: "AspNetRoles");

            migrationBuilder.DropTable(
                name: "SERVICE_AGREEMENT");

            migrationBuilder.DropTable(
                name: "TASK");

            migrationBuilder.DropTable(
                name: "LKP_TEAM_ROLE");

            migrationBuilder.DropTable(
                name: "OUTBOX_MESSAGE");

            migrationBuilder.DropTable(
                name: "WORK_ITEM_COMMENT");

            migrationBuilder.DropTable(
                name: "DOCUMENT");

            migrationBuilder.DropTable(
                name: "REASON_ITEM");

            migrationBuilder.DropTable(
                name: "PROJECT");

            migrationBuilder.DropTable(
                name: "REASON_LIST");

            migrationBuilder.DropTable(
                name: "PROJECT_TYPE");

            migrationBuilder.DropTable(
                name: "TICKET");

            migrationBuilder.DropTable(
                name: "WORK_CATEGORY");

            migrationBuilder.DropTable(
                name: "SERVICE_RECIPIENT");

            migrationBuilder.DropTable(
                name: "TICKET_TYPE");

            migrationBuilder.DropTable(
                name: "WORK_ITEM");

            migrationBuilder.DropTable(
                name: "TEAM");

            migrationBuilder.DropTable(
                name: "SLA_POLICY");

            migrationBuilder.DropTable(
                name: "DOMAIN_PRIORITY");

            migrationBuilder.DropTable(
                name: "WORKFLOW_STATUS");

            migrationBuilder.DropTable(
                name: "HR_EMPLOYEE");

            migrationBuilder.DropTable(
                name: "LKP_PRIORITY_LEVEL");

            migrationBuilder.DropTable(
                name: "LKP_STATUS_CATEGORY");

            migrationBuilder.DropTable(
                name: "WORK_DOMAIN");

            migrationBuilder.DropTable(
                name: "HR_JOB_TITLE");

            migrationBuilder.DropTable(
                name: "AspNetUsers");

            migrationBuilder.DropTable(
                name: "SLA_CALENDAR");

            migrationBuilder.DropTable(
                name: "HR_DEPARTMENT");

            migrationBuilder.DropTable(
                name: "HR_BRANCH");

            migrationBuilder.DropTable(
                name: "HR_DEPARTMENT_TYPE");

            migrationBuilder.DropTable(
                name: "HR_COMPANY");
        }
    }
}
