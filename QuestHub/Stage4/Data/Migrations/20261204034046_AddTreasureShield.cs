using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace QuestHub.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddTreasureShield : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTime>(
                name: "LastPlayedUtc",
                table: "Players",
                type: "datetime(6)",
                nullable: true);

            migrationBuilder.InsertData(
                table: "Items",
                columns: new[] { "Id", "AttackBonus", "BasePrice", "Category", "Defence", "Healing", "Name" },
                values: new object[] { 8, 0, 12m, "Shield", 0, 0, "Treasure Shield" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DeleteData(
                table: "Items",
                keyColumn: "Id",
                keyValue: 8);

            migrationBuilder.DropColumn(
                name: "LastPlayedUtc",
                table: "Players");
        }
    }
}
