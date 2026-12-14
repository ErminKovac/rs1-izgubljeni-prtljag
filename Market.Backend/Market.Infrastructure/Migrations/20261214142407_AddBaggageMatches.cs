using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Market.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddBaggageMatches : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "BaggageMatches",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ReportId = table.Column<int>(type: "int", nullable: false),
                    FoundBaggageId = table.Column<int>(type: "int", nullable: false),
                    Status = table.Column<int>(type: "int", nullable: false),
                    Score = table.Column<int>(type: "int", nullable: false),
                    DecidedById = table.Column<int>(type: "int", nullable: false),
                    DecidedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    Note = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    IsDeleted = table.Column<bool>(type: "bit", nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    ModifiedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_BaggageMatches", x => x.Id);
                    table.CheckConstraint("CK_BaggageMatches_Score", "[Score] BETWEEN 0 AND 100");
                    table.CheckConstraint("CK_BaggageMatches_Status", "[Status] BETWEEN 1 AND 2");
                    table.ForeignKey(
                        name: "FK_BaggageMatches_FoundBaggage_FoundBaggageId",
                        column: x => x.FoundBaggageId,
                        principalTable: "FoundBaggage",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_BaggageMatches_LostBaggageReports_ReportId",
                        column: x => x.ReportId,
                        principalTable: "LostBaggageReports",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_BaggageMatches_Users_DecidedById",
                        column: x => x.DecidedById,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_BaggageMatches_DecidedById",
                table: "BaggageMatches",
                column: "DecidedById");

            migrationBuilder.CreateIndex(
                name: "IX_BaggageMatches_ReportId_FoundBaggageId",
                table: "BaggageMatches",
                columns: new[] { "ReportId", "FoundBaggageId" },
                unique: true,
                filter: "[IsDeleted] = 0");

            migrationBuilder.CreateIndex(
                name: "UX_BaggageMatches_FoundBaggageId_Confirmed",
                table: "BaggageMatches",
                column: "FoundBaggageId",
                unique: true,
                filter: "[Status] = 1 AND [IsDeleted] = 0");

            migrationBuilder.CreateIndex(
                name: "UX_BaggageMatches_ReportId_Confirmed",
                table: "BaggageMatches",
                column: "ReportId",
                unique: true,
                filter: "[Status] = 1 AND [IsDeleted] = 0");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "BaggageMatches");
        }
    }
}
