using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace NADRMS.Migrations;

/// <inheritdoc />
public partial class _20261211184254_Initial : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "ActivityLogs",
            columns: table => new
            {
                Id = table.Column<int>(type: "int", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                UserName = table.Column<string>(type: "nvarchar(max)", nullable: false),
                Action = table.Column<string>(type: "nvarchar(max)", nullable: false),
                Details = table.Column<string>(type: "nvarchar(max)", nullable: true),
                Timestamp = table.Column<DateTime>(type: "datetime2", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_ActivityLogs", x => x.Id);
            });

        migrationBuilder.CreateTable(
            name: "Classes",
            columns: table => new
            {
                Id = table.Column<int>(type: "int", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                ClassName = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Classes", x => x.Id);
            });

        migrationBuilder.CreateTable(
            name: "Exams",
            columns: table => new
            {
                Id = table.Column<int>(type: "int", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                ExamName = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                Session = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                ExamDate = table.Column<DateTime>(type: "datetime2", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Exams", x => x.Id);
            });

        migrationBuilder.CreateTable(
            name: "GradingScales",
            columns: table => new
            {
                Id = table.Column<int>(type: "int", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                ScaleName = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_GradingScales", x => x.Id);
            });

        migrationBuilder.CreateTable(
            name: "ResultPolicies",
            columns: table => new
            {
                Id = table.Column<int>(type: "int", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                PolicyName = table.Column<string>(type: "nvarchar(max)", nullable: false),
                PassMark = table.Column<decimal>(type: "decimal(5,2)", nullable: false),
                FailIfAnySubjectFails = table.Column<bool>(type: "bit", nullable: false),
                DecimalPlacesForGPA = table.Column<int>(type: "int", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_ResultPolicies", x => x.Id);
            });

        migrationBuilder.CreateTable(
            name: "Users",
            columns: table => new
            {
                Id = table.Column<int>(type: "int", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                Username = table.Column<string>(type: "nvarchar(max)", nullable: false),
                PasswordHash = table.Column<string>(type: "nvarchar(max)", nullable: false),
                FullName = table.Column<string>(type: "nvarchar(max)", nullable: false),
                Role = table.Column<string>(type: "nvarchar(max)", nullable: false),
                IsActive = table.Column<bool>(type: "bit", nullable: false),
                CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                CreatedBy = table.Column<string>(type: "nvarchar(max)", nullable: true),
                UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                UpdatedBy = table.Column<string>(type: "nvarchar(max)", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Users", x => x.Id);
            });

        migrationBuilder.CreateTable(
            name: "Sections",
            columns: table => new
            {
                Id = table.Column<int>(type: "int", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                SectionName = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false),
                ClassId = table.Column<int>(type: "int", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Sections", x => x.Id);
                table.ForeignKey(
                    name: "FK_Sections_Classes_ClassId",
                    column: x => x.ClassId,
                    principalTable: "Classes",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "Subjects",
            columns: table => new
            {
                Id = table.Column<int>(type: "int", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                SubjectName = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                SubjectOrder = table.Column<int>(type: "int", nullable: false),
                ClassId = table.Column<int>(type: "int", nullable: false),
                IsOptional = table.Column<bool>(type: "bit", nullable: false),
                WrittenOnly = table.Column<bool>(type: "bit", nullable: false),
                WrittenFullMark = table.Column<int>(type: "int", nullable: false),
                CQFullMark = table.Column<int>(type: "int", nullable: false),
                MCQFullMark = table.Column<int>(type: "int", nullable: false),
                IsPractical = table.Column<bool>(type: "bit", nullable: false),
                PracticalFullMark = table.Column<int>(type: "int", nullable: false),
                Group = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                CreatedBy = table.Column<string>(type: "nvarchar(max)", nullable: true),
                CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                UpdatedBy = table.Column<string>(type: "nvarchar(max)", nullable: true),
                UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Subjects", x => x.Id);
                table.ForeignKey(
                    name: "FK_Subjects_Classes_ClassId",
                    column: x => x.ClassId,
                    principalTable: "Classes",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "GradeRanges",
            columns: table => new
            {
                Id = table.Column<int>(type: "int", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                GradingScaleId = table.Column<int>(type: "int", nullable: false),
                MinPercentage = table.Column<decimal>(type: "decimal(5,2)", nullable: false),
                MaxPercentage = table.Column<decimal>(type: "decimal(5,2)", nullable: false),
                LetterGrade = table.Column<string>(type: "nvarchar(5)", maxLength: 5, nullable: false),
                GradePoint = table.Column<decimal>(type: "decimal(3,2)", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_GradeRanges", x => x.Id);
                table.ForeignKey(
                    name: "FK_GradeRanges_GradingScales_GradingScaleId",
                    column: x => x.GradingScaleId,
                    principalTable: "GradingScales",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "Students",
            columns: table => new
            {
                Id = table.Column<int>(type: "int", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                Name = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                ClassId = table.Column<int>(type: "int", nullable: false),
                SectionId = table.Column<int>(type: "int", nullable: false),
                Roll = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                Session = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                Group = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                CreatedBy = table.Column<string>(type: "nvarchar(max)", nullable: true),
                CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                UpdatedBy = table.Column<string>(type: "nvarchar(max)", nullable: true),
                UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Students", x => x.Id);
                table.ForeignKey(
                    name: "FK_Students_Classes_ClassId",
                    column: x => x.ClassId,
                    principalTable: "Classes",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_Students_Sections_SectionId",
                    column: x => x.SectionId,
                    principalTable: "Sections",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "ExamSubjects",
            columns: table => new
            {
                Id = table.Column<int>(type: "int", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                ExamId = table.Column<int>(type: "int", nullable: false),
                ClassId = table.Column<int>(type: "int", nullable: false),
                SubjectId = table.Column<int>(type: "int", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_ExamSubjects", x => x.Id);
                table.ForeignKey(
                    name: "FK_ExamSubjects_Classes_ClassId",
                    column: x => x.ClassId,
                    principalTable: "Classes",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_ExamSubjects_Exams_ExamId",
                    column: x => x.ExamId,
                    principalTable: "Exams",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
                table.ForeignKey(
                    name: "FK_ExamSubjects_Subjects_SubjectId",
                    column: x => x.SubjectId,
                    principalTable: "Subjects",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "ExamResults",
            columns: table => new
            {
                Id = table.Column<int>(type: "int", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                StudentId = table.Column<int>(type: "int", nullable: false),
                ExamId = table.Column<int>(type: "int", nullable: false),
                TotalMarks = table.Column<decimal>(type: "decimal(8,2)", nullable: false),
                FullMarks = table.Column<decimal>(type: "decimal(8,2)", nullable: false),
                Percentage = table.Column<decimal>(type: "decimal(5,2)", nullable: false),
                GPA = table.Column<decimal>(type: "decimal(3,2)", nullable: false),
                FinalGrade = table.Column<string>(type: "nvarchar(5)", maxLength: 5, nullable: true),
                IsPassed = table.Column<bool>(type: "bit", nullable: false),
                MeritPosition = table.Column<int>(type: "int", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_ExamResults", x => x.Id);
                table.ForeignKey(
                    name: "FK_ExamResults_Exams_ExamId",
                    column: x => x.ExamId,
                    principalTable: "Exams",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_ExamResults_Students_StudentId",
                    column: x => x.StudentId,
                    principalTable: "Students",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "Marks",
            columns: table => new
            {
                Id = table.Column<int>(type: "int", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                StudentId = table.Column<int>(type: "int", nullable: false),
                ExamId = table.Column<int>(type: "int", nullable: false),
                SubjectId = table.Column<int>(type: "int", nullable: false),
                WrittenMark = table.Column<decimal>(type: "decimal(5,2)", nullable: true),
                CQMark = table.Column<decimal>(type: "decimal(5,2)", nullable: true),
                MCQMark = table.Column<decimal>(type: "decimal(5,2)", nullable: true),
                PracticalMark = table.Column<decimal>(type: "decimal(5,2)", nullable: true),
                TotalMarks = table.Column<decimal>(type: "decimal(5,2)", nullable: false),
                CreatedBy = table.Column<string>(type: "nvarchar(max)", nullable: true),
                CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                UpdatedBy = table.Column<string>(type: "nvarchar(max)", nullable: true),
                UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Marks", x => x.Id);
                table.ForeignKey(
                    name: "FK_Marks_Exams_ExamId",
                    column: x => x.ExamId,
                    principalTable: "Exams",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_Marks_Students_StudentId",
                    column: x => x.StudentId,
                    principalTable: "Students",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
                table.ForeignKey(
                    name: "FK_Marks_Subjects_SubjectId",
                    column: x => x.SubjectId,
                    principalTable: "Subjects",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "ExamResultDetails",
            columns: table => new
            {
                Id = table.Column<int>(type: "int", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                ExamResultId = table.Column<int>(type: "int", nullable: false),
                SubjectId = table.Column<int>(type: "int", nullable: false),
                ObtainedMarks = table.Column<decimal>(type: "decimal(5,2)", nullable: false),
                FullMarks = table.Column<decimal>(type: "decimal(5,2)", nullable: false),
                GradePoint = table.Column<decimal>(type: "decimal(3,2)", nullable: false),
                LetterGrade = table.Column<string>(type: "nvarchar(5)", maxLength: 5, nullable: true),
                IsPassed = table.Column<bool>(type: "bit", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_ExamResultDetails", x => x.Id);
                table.ForeignKey(
                    name: "FK_ExamResultDetails_ExamResults_ExamResultId",
                    column: x => x.ExamResultId,
                    principalTable: "ExamResults",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
                table.ForeignKey(
                    name: "FK_ExamResultDetails_Subjects_SubjectId",
                    column: x => x.SubjectId,
                    principalTable: "Subjects",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateIndex(
            name: "IX_ExamResultDetails_ExamResultId",
            table: "ExamResultDetails",
            column: "ExamResultId");

        migrationBuilder.CreateIndex(
            name: "IX_ExamResultDetails_SubjectId",
            table: "ExamResultDetails",
            column: "SubjectId");

        migrationBuilder.CreateIndex(
            name: "IX_ExamResults_ExamId",
            table: "ExamResults",
            column: "ExamId");

        migrationBuilder.CreateIndex(
            name: "IX_ExamResults_StudentId",
            table: "ExamResults",
            column: "StudentId");

        migrationBuilder.CreateIndex(
            name: "IX_ExamSubjects_ClassId",
            table: "ExamSubjects",
            column: "ClassId");

        migrationBuilder.CreateIndex(
            name: "IX_ExamSubjects_ExamId_ClassId_SubjectId",
            table: "ExamSubjects",
            columns: new[] { "ExamId", "ClassId", "SubjectId" },
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_ExamSubjects_SubjectId",
            table: "ExamSubjects",
            column: "SubjectId");

        migrationBuilder.CreateIndex(
            name: "IX_GradeRanges_GradingScaleId",
            table: "GradeRanges",
            column: "GradingScaleId");

        migrationBuilder.CreateIndex(
            name: "IX_Marks_ExamId",
            table: "Marks",
            column: "ExamId");

        migrationBuilder.CreateIndex(
            name: "IX_Marks_StudentId_ExamId_SubjectId",
            table: "Marks",
            columns: new[] { "StudentId", "ExamId", "SubjectId" },
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_Marks_SubjectId",
            table: "Marks",
            column: "SubjectId");

        migrationBuilder.CreateIndex(
            name: "IX_Sections_ClassId",
            table: "Sections",
            column: "ClassId");

        migrationBuilder.CreateIndex(
            name: "IX_Students_ClassId_SectionId_Roll_Session",
            table: "Students",
            columns: new[] { "ClassId", "SectionId", "Roll", "Session" },
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_Students_SectionId",
            table: "Students",
            column: "SectionId");

        migrationBuilder.CreateIndex(
            name: "IX_Subjects_ClassId",
            table: "Subjects",
            column: "ClassId");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "ActivityLogs");

        migrationBuilder.DropTable(
            name: "ExamResultDetails");

        migrationBuilder.DropTable(
            name: "ExamSubjects");

        migrationBuilder.DropTable(
            name: "GradeRanges");

        migrationBuilder.DropTable(
            name: "Marks");

        migrationBuilder.DropTable(
            name: "ResultPolicies");

        migrationBuilder.DropTable(
            name: "Users");

        migrationBuilder.DropTable(
            name: "ExamResults");

        migrationBuilder.DropTable(
            name: "GradingScales");

        migrationBuilder.DropTable(
            name: "Subjects");

        migrationBuilder.DropTable(
            name: "Exams");

        migrationBuilder.DropTable(
            name: "Students");

        migrationBuilder.DropTable(
            name: "Sections");

        migrationBuilder.DropTable(
            name: "Classes");
    }
}
