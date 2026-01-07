using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace DAL.Migrations
{
    /// <inheritdoc />
    public partial class AddFinancialSummaryTable : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "FinancialSummaries",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    UserId = table.Column<int>(type: "integer", nullable: false),
                    Month = table.Column<int>(type: "integer", nullable: false),
                    Year = table.Column<int>(type: "integer", nullable: false),
                    TotalIncome = table.Column<decimal>(type: "numeric(10,2)", nullable: false),
                    TotalSpent = table.Column<decimal>(type: "numeric(10,2)", nullable: false),
                    TotalSaved = table.Column<decimal>(type: "numeric(10,2)", nullable: false),
                    CreateDateTime = table.Column<DateTime>(type: "timestamp without time zone", nullable: false),
                    ModifyDateTime = table.Column<DateTime>(type: "timestamp without time zone", nullable: false),
                    DeleteDateTime = table.Column<DateTime>(type: "timestamp without time zone", nullable: true),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_FinancialSummaries", x => x.Id);
                    table.ForeignKey(
                        name: "FK_FinancialSummaries_AspNetUsers_UserId",
                        column: x => x.UserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_FinancialSummaries_UserId",
                table: "FinancialSummaries",
                column: "UserId");

            migrationBuilder.CreateIndex(
                name: "IX_FinancialSummaries_UserId_Month_Year",
                table: "FinancialSummaries",
                columns: new[] { "UserId", "Month", "Year" },
                unique: true,
                filter: "\"DeleteDateTime\" IS NULL");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "FinancialSummaries");
        }
    }
}
