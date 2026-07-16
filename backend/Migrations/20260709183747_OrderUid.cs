using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace POSModern.Api.Migrations
{
    /// <inheritdoc />
    public partial class OrderUid : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "Uid",
                table: "Orders",
                type: "uniqueidentifier",
                nullable: false,
                defaultValueSql: "NEWID()");

            migrationBuilder.CreateIndex(
                name: "IX_Orders_Uid",
                table: "Orders",
                column: "Uid",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Orders_Uid",
                table: "Orders");

            migrationBuilder.DropColumn(
                name: "Uid",
                table: "Orders");
        }
    }
}
