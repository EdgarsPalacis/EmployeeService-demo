using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EmployeeService.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class SalaryCalculations : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "SalaryCalculations",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "TEXT", nullable: false),
                    Month = table.Column<string>(type: "TEXT", maxLength: 7, nullable: false),
                    Status = table.Column<string>(type: "TEXT", maxLength: 20, nullable: false),
                    FinalizedAt = table.Column<DateTimeOffset>(type: "TEXT", nullable: false),
                    RevokedAt = table.Column<DateTimeOffset>(type: "TEXT", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SalaryCalculations", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "SalaryCalculationLines",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    EmployeeId = table.Column<Guid>(type: "TEXT", nullable: false),
                    EmploymentPeriodId = table.Column<Guid>(type: "TEXT", nullable: false),
                    Rate = table.Column<decimal>(type: "TEXT", nullable: false),
                    FirstWorkDate = table.Column<DateOnly>(type: "TEXT", nullable: false),
                    LastWorkDate = table.Column<DateOnly>(type: "TEXT", nullable: false),
                    Minutes = table.Column<int>(type: "INTEGER", nullable: false),
                    Amount = table.Column<decimal>(type: "TEXT", nullable: false),
                    SalaryCalculationId = table.Column<Guid>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SalaryCalculationLines", x => x.Id);
                    table.ForeignKey(
                        name: "FK_SalaryCalculationLines_Employees_EmployeeId",
                        column: x => x.EmployeeId,
                        principalTable: "Employees",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_SalaryCalculationLines_SalaryCalculations_SalaryCalculationId",
                        column: x => x.SalaryCalculationId,
                        principalTable: "SalaryCalculations",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_TimeEntries_WorkDate",
                table: "TimeEntries",
                column: "WorkDate");

            migrationBuilder.CreateIndex(
                name: "IX_SalaryCalculationLines_EmployeeId",
                table: "SalaryCalculationLines",
                column: "EmployeeId");

            migrationBuilder.CreateIndex(
                name: "IX_SalaryCalculationLines_SalaryCalculationId",
                table: "SalaryCalculationLines",
                column: "SalaryCalculationId");

            migrationBuilder.CreateIndex(
                name: "IX_SalaryCalculations_Month",
                table: "SalaryCalculations",
                column: "Month",
                unique: true,
                filter: "\"Status\" = 'Finalized'");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "SalaryCalculationLines");

            migrationBuilder.DropTable(
                name: "SalaryCalculations");

            migrationBuilder.DropIndex(
                name: "IX_TimeEntries_WorkDate",
                table: "TimeEntries");
        }
    }
}
