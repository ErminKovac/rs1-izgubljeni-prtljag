using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Market.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddAirlineCheckConstraints : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddCheckConstraint(
                name: "CK_Airlines_MaxCompensationAmount",
                table: "Airlines",
                sql: "[MaxCompensationAmount] > 0 AND [MaxCompensationAmount] <= 100000");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Airlines_SearchPeriodDays",
                table: "Airlines",
                sql: "[SearchPeriodDays] BETWEEN 1 AND 90");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_Airlines_MaxCompensationAmount",
                table: "Airlines");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Airlines_SearchPeriodDays",
                table: "Airlines");
        }
    }
}
