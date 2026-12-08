using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Market.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddUserRoles : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "AirportId",
                table: "Users",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "IsCourier",
                table: "Users",
                type: "bit",
                nullable: false,
                defaultValue: false);

            // Employees that already exist (seeded before issue #5) have no airport yet, and the check constraint
            // below would fail for them. They get Sarajevo (SJJ), or the first airport if SJJ does not exist.
            migrationBuilder.Sql("""
                UPDATE [Users]
                SET [AirportId] = COALESCE(
                    (SELECT TOP 1 [Id] FROM [Airports] WHERE [IataCode] = 'SJJ' AND [IsDeleted] = 0),
                    (SELECT MIN([Id]) FROM [Airports] WHERE [IsDeleted] = 0))
                WHERE [IsEmployee] = 1 AND [AirportId] IS NULL;
                """);

            migrationBuilder.CreateIndex(
                name: "IX_Users_AirportId",
                table: "Users",
                column: "AirportId");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Users_EmployeeAirport",
                table: "Users",
                sql: "([IsEmployee] = 1 AND [AirportId] IS NOT NULL) OR ([IsEmployee] = 0 AND [AirportId] IS NULL)");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Users_EmployeeOrCourier",
                table: "Users",
                sql: "NOT ([IsEmployee] = 1 AND [IsCourier] = 1)");

            migrationBuilder.AddForeignKey(
                name: "FK_Users_Airports_AirportId",
                table: "Users",
                column: "AirportId",
                principalTable: "Airports",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Users_Airports_AirportId",
                table: "Users");

            migrationBuilder.DropIndex(
                name: "IX_Users_AirportId",
                table: "Users");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Users_EmployeeAirport",
                table: "Users");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Users_EmployeeOrCourier",
                table: "Users");

            migrationBuilder.DropColumn(
                name: "AirportId",
                table: "Users");

            migrationBuilder.DropColumn(
                name: "IsCourier",
                table: "Users");
        }
    }
}
