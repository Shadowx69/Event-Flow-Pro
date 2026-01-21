using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EventFlowPro.Api.Migrations
{
    /// <inheritdoc />
    public partial class AddCheckoutFields : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "CheckedIn",
                table: "Attendees",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<DateTime>(
                name: "CheckedInAt",
                table: "Attendees",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "CheckedOutAt",
                table: "Attendees",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "CheckedOutBy",
                table: "Attendees",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<byte[]>(
                name: "RowVersion",
                table: "Attendees",
                type: "rowversion",
                rowVersion: true,
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "CheckedIn",
                table: "Attendees");

            migrationBuilder.DropColumn(
                name: "CheckedInAt",
                table: "Attendees");

            migrationBuilder.DropColumn(
                name: "CheckedOutAt",
                table: "Attendees");

            migrationBuilder.DropColumn(
                name: "CheckedOutBy",
                table: "Attendees");

            migrationBuilder.DropColumn(
                name: "RowVersion",
                table: "Attendees");
        }
    }
}
