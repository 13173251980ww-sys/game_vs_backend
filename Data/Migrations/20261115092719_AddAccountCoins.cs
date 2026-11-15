using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace game_vs_backend.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddAccountCoins : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "Coins",
                table: "Accounts",
                type: "int",
                nullable: false,
                defaultValue: 0);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Coins",
                table: "Accounts");
        }
    }
}
