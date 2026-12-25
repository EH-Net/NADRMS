using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace NADRMS.Migrations;

/// <inheritdoc />
public partial class _20261225043403_AddRoomShiftAndMixedType : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<string>(
            name: "Shift",
            table: "ExamRooms",
            type: "nvarchar(20)",
            maxLength: 20,
            nullable: false,
            defaultValue: "");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn(
            name: "Shift",
            table: "ExamRooms");
    }
}
