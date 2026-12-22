using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace NADRMS.Migrations;

/// <inheritdoc />
public partial class _20261222094300_FixSeatPlanCascade : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "ExamRooms",
            columns: table => new
            {
                Id = table.Column<int>(type: "int", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                ExamId = table.Column<int>(type: "int", nullable: false),
                ClassId = table.Column<int>(type: "int", nullable: false),
                RoomName = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                RoomType = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false),
                LeftBenches = table.Column<int>(type: "int", nullable: false),
                RightBenches = table.Column<int>(type: "int", nullable: false),
                StudentsPerBench = table.Column<int>(type: "int", nullable: false),
                Remarks = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_ExamRooms", x => x.Id);
                table.ForeignKey(
                    name: "FK_ExamRooms_Classes_ClassId",
                    column: x => x.ClassId,
                    principalTable: "Classes",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
                table.ForeignKey(
                    name: "FK_ExamRooms_Exams_ExamId",
                    column: x => x.ExamId,
                    principalTable: "Exams",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "SeatPlans",
            columns: table => new
            {
                Id = table.Column<int>(type: "int", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                ExamId = table.Column<int>(type: "int", nullable: false),
                StudentId = table.Column<int>(type: "int", nullable: false),
                ExamRoomId = table.Column<int>(type: "int", nullable: false),
                SeatNo = table.Column<int>(type: "int", nullable: false),
                BenchSide = table.Column<int>(type: "int", nullable: false),
                BenchNumber = table.Column<int>(type: "int", nullable: false),
                PositionInBench = table.Column<int>(type: "int", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_SeatPlans", x => x.Id);
                table.ForeignKey(
                    name: "FK_SeatPlans_ExamRooms_ExamRoomId",
                    column: x => x.ExamRoomId,
                    principalTable: "ExamRooms",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
                table.ForeignKey(
                    name: "FK_SeatPlans_Exams_ExamId",
                    column: x => x.ExamId,
                    principalTable: "Exams",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_SeatPlans_Students_StudentId",
                    column: x => x.StudentId,
                    principalTable: "Students",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateIndex(
            name: "IX_ExamRooms_ClassId",
            table: "ExamRooms",
            column: "ClassId");

        migrationBuilder.CreateIndex(
            name: "IX_ExamRooms_ExamId",
            table: "ExamRooms",
            column: "ExamId");

        migrationBuilder.CreateIndex(
            name: "IX_SeatPlans_ExamId_StudentId",
            table: "SeatPlans",
            columns: new[] { "ExamId", "StudentId" },
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_SeatPlans_ExamRoomId",
            table: "SeatPlans",
            column: "ExamRoomId");

        migrationBuilder.CreateIndex(
            name: "IX_SeatPlans_StudentId",
            table: "SeatPlans",
            column: "StudentId");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "SeatPlans");

        migrationBuilder.DropTable(
            name: "ExamRooms");
    }
}
