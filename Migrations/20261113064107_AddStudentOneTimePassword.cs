using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace STI_VoterSystem.Migrations
{
    /// <inheritdoc />
    public partial class AddStudentOneTimePassword : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTime>(
                name: "OneTimePasswordExpiresAt",
                table: "Users",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "OneTimePasswordHash",
                table: "Users",
                type: "nvarchar(255)",
                maxLength: 255,
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "OneTimePasswordExpiresAt",
                table: "Users");

            migrationBuilder.DropColumn(
                name: "OneTimePasswordHash",
                table: "Users");
        }
    }
}
