using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Market.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddLostBaggageStatusHistory : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "LostBaggageStatusHistory",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ReportId = table.Column<int>(type: "int", nullable: false),
                    OldStatus = table.Column<int>(type: "int", nullable: true),
                    NewStatus = table.Column<int>(type: "int", nullable: false),
                    ChangedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    ChangedById = table.Column<int>(type: "int", nullable: true),
                    Note = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    IsDeleted = table.Column<bool>(type: "bit", nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    ModifiedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_LostBaggageStatusHistory", x => x.Id);
                    table.CheckConstraint("CK_LostBaggageStatusHistory_NewStatus", "[NewStatus] BETWEEN 1 AND 7");
                    table.CheckConstraint("CK_LostBaggageStatusHistory_OldStatus", "[OldStatus] IS NULL OR [OldStatus] BETWEEN 1 AND 7");
                    table.ForeignKey(
                        name: "FK_LostBaggageStatusHistory_LostBaggageReports_ReportId",
                        column: x => x.ReportId,
                        principalTable: "LostBaggageReports",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_LostBaggageStatusHistory_Users_ChangedById",
                        column: x => x.ChangedById,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_LostBaggageStatusHistory_ChangedById",
                table: "LostBaggageStatusHistory",
                column: "ChangedById");

            migrationBuilder.CreateIndex(
                name: "IX_LostBaggageStatusHistory_ReportId_ChangedAtUtc",
                table: "LostBaggageStatusHistory",
                columns: new[] { "ReportId", "ChangedAtUtc" });

            // Reports created before this migration get their first history row (none → current status),
            // so every report has a history. Until now only "Reported" existed, set by the passenger.
            migrationBuilder.Sql(@"
                INSERT INTO LostBaggageStatusHistory (ReportId, OldStatus, NewStatus, ChangedAtUtc, ChangedById, Note, IsDeleted, CreatedAtUtc)
                SELECT r.Id, NULL, r.Status, r.ReportedAtUtc, r.PassengerId, NULL, 0, SYSUTCDATETIME()
                FROM LostBaggageReports r
                WHERE NOT EXISTS (SELECT 1 FROM LostBaggageStatusHistory h WHERE h.ReportId = r.Id);");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "LostBaggageStatusHistory");
        }
    }
}
