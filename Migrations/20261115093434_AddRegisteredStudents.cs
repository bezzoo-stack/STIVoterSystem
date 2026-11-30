using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace STI_VoterSystem.Migrations
{
    /// <inheritdoc />
    public partial class AddRegisteredStudents : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "RegisteredStudentId",
                table: "Candidates",
                type: "int",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "RegisteredStudents",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    FullName = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Program = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    YearLevel = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    NormalizedName = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RegisteredStudents", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Candidates_RegisteredStudentId_PositionId",
                table: "Candidates",
                columns: new[] { "RegisteredStudentId", "PositionId" },
                unique: true,
                filter: "[RegisteredStudentId] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_RegisteredStudents_NormalizedName",
                table: "RegisteredStudents",
                column: "NormalizedName",
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "FK_Candidates_RegisteredStudents_RegisteredStudentId",
                table: "Candidates",
                column: "RegisteredStudentId",
                principalTable: "RegisteredStudents",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Candidates_RegisteredStudents_RegisteredStudentId",
                table: "Candidates");

            migrationBuilder.DropTable(
                name: "RegisteredStudents");

            migrationBuilder.DropIndex(
                name: "IX_Candidates_RegisteredStudentId_PositionId",
                table: "Candidates");

            migrationBuilder.DropColumn(
                name: "RegisteredStudentId",
                table: "Candidates");
        }
    }
}
