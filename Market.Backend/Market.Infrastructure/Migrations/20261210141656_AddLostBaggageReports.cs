using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Market.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddLostBaggageReports : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "LostBaggageReports",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    PassengerId = table.Column<int>(type: "int", nullable: false),
                    FlightId = table.Column<int>(type: "int", nullable: false),
                    TagNumber = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: true),
                    BaggageType = table.Column<int>(type: "int", nullable: false),
                    Color = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    Description = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: false),
                    Status = table.Column<int>(type: "int", nullable: false),
                    ReportedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    IsDeleted = table.Column<bool>(type: "bit", nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    ModifiedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_LostBaggageReports", x => x.Id);
                    table.CheckConstraint("CK_LostBaggageReports_Status", "[Status] BETWEEN 1 AND 7");
                    table.ForeignKey(
                        name: "FK_LostBaggageReports_Flights_FlightId",
                        column: x => x.FlightId,
                        principalTable: "Flights",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_LostBaggageReports_Users_PassengerId",
                        column: x => x.PassengerId,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_LostBaggageReports_FlightId",
                table: "LostBaggageReports",
                column: "FlightId");

            migrationBuilder.CreateIndex(
                name: "IX_LostBaggageReports_PassengerId_ReportedAtUtc",
                table: "LostBaggageReports",
                columns: new[] { "PassengerId", "ReportedAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_LostBaggageReports_Status",
                table: "LostBaggageReports",
                column: "Status");

            migrationBuilder.CreateIndex(
                name: "IX_LostBaggageReports_TagNumber",
                table: "LostBaggageReports",
                column: "TagNumber");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "LostBaggageReports");
        }
    }
}
