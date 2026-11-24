using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace game_vs_backend.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddRoomBattleId : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "BattleId",
                table: "Rooms",
                type: "char(36)",
                nullable: true,
                collation: "ascii_general_ci");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "BattleId",
                table: "Rooms");
        }
    }
}
