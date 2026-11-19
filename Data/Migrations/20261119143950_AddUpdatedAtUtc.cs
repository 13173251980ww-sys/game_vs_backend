using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace game_vs_backend.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddUpdatedAtUtc : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            foreach (var table in new[] { "Accounts", "Characters", "FriendRequests", "Rooms" })
            {
                migrationBuilder.AddColumn<DateTime>(
                    name: "UpdatedAtUtc",
                    table: table,
                    type: "datetime(6)",
                    nullable: true);

                // 旧记录没有历史更新时间，以迁移执行时的 UTC 时间初始化。
                migrationBuilder.Sql(
                    $"UPDATE `{table}` SET `UpdatedAtUtc` = UTC_TIMESTAMP(6) WHERE `UpdatedAtUtc` IS NULL;");

                migrationBuilder.AlterColumn<DateTime>(
                    name: "UpdatedAtUtc",
                    table: table,
                    type: "datetime(6)",
                    nullable: false,
                    oldClrType: typeof(DateTime),
                    oldType: "datetime(6)",
                    oldNullable: true);
            }
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "UpdatedAtUtc",
                table: "Rooms");

            migrationBuilder.DropColumn(
                name: "UpdatedAtUtc",
                table: "FriendRequests");

            migrationBuilder.DropColumn(
                name: "UpdatedAtUtc",
                table: "Characters");

            migrationBuilder.DropColumn(
                name: "UpdatedAtUtc",
                table: "Accounts");
        }
    }
}
