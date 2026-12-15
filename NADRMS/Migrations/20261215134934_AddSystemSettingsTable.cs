using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace NADRMS.Migrations;

/// <inheritdoc />
public partial class _20261215134934_AddSystemSettingsTable : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "SystemSettings",
            columns: table => new
            {
                Id = table.Column<int>(type: "int", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                MadrasahNameEn = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                MadrasahNameBn = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                BoardName = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                CurrentSession = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                PublishDateText = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                ControllerName = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                SuperintendentName = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                UpdatedBy = table.Column<string>(type: "nvarchar(max)", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_SystemSettings", x => x.Id);
            });
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "SystemSettings");
    }
}
