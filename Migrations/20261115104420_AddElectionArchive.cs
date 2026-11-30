using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace STI_VoterSystem.Migrations
{
    /// <inheritdoc />
    public partial class AddElectionArchive : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTime>(
                name: "ArchivedAt",
                table: "ElectionSettings",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "IsArchived",
                table: "ElectionSettings",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.CreateTable(
                name: "ElectionGraduates",
                columns: table => new
                {
                    ElectionGraduateId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ElectionId = table.Column<int>(type: "int", nullable: false),
                    StudentId = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    FullName = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Email = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    Course = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Program = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    YearLevel = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    ArchivedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ElectionGraduates", x => x.ElectionGraduateId);
                    table.ForeignKey(
                        name: "FK_ElectionGraduates_ElectionSettings_ElectionId",
                        column: x => x.ElectionId,
                        principalTable: "ElectionSettings",
                        principalColumn: "ElectionId",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_ElectionGraduates_ElectionId",
                table: "ElectionGraduates",
                column: "ElectionId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ElectionGraduates");

            migrationBuilder.DropColumn(
                name: "ArchivedAt",
                table: "ElectionSettings");

            migrationBuilder.DropColumn(
                name: "IsArchived",
                table: "ElectionSettings");
        }
    }
}
