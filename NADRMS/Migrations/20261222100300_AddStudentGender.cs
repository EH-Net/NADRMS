using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace NADRMS.Migrations;

/// <inheritdoc />
public partial class _20261222100300_AddStudentGender : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<string>(
            name: "Gender",
            table: "Students",
            type: "nvarchar(10)",
            maxLength: 10,
            nullable: true);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn(
            name: "Gender",
            table: "Students");
    }
}
