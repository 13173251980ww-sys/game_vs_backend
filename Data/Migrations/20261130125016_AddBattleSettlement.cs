using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace game_vs_backend.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddBattleSettlement : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "BattleOutcome",
                table: "Rooms",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "LossCount",
                table: "Accounts",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "WinCount",
                table: "Accounts",
                type: "int",
                nullable: false,
                defaultValue: 0);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "BattleOutcome",
                table: "Rooms");

            migrationBuilder.DropColumn(
                name: "LossCount",
                table: "Accounts");

            migrationBuilder.DropColumn(
                name: "WinCount",
                table: "Accounts");
        }
    }
}
