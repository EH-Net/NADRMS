using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace NADRMS.Migrations;

/// <inheritdoc />
public partial class _20261230055730_AddSpecialConsiderationToExamResult : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<bool>(
            name: "IsSpecialConsideration",
            table: "ExamResults",
            type: "bit",
            nullable: false,
            defaultValue: false);

        migrationBuilder.AddColumn<DateTime>(
            name: "ModifiedAt",
            table: "ExamResults",
            type: "datetime2",
            nullable: true);

        migrationBuilder.AddColumn<string>(
            name: "ModifiedBy",
            table: "ExamResults",
            type: "nvarchar(max)",
            nullable: true);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn(
            name: "IsSpecialConsideration",
            table: "ExamResults");

        migrationBuilder.DropColumn(
            name: "ModifiedAt",
            table: "ExamResults");

        migrationBuilder.DropColumn(
            name: "ModifiedBy",
            table: "ExamResults");
    }
}
