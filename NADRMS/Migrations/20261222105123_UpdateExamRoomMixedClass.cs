using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace NADRMS.Migrations;

/// <inheritdoc />
public partial class _20261222105123_UpdateExamRoomMixedClass : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropForeignKey(
            name: "FK_ExamRooms_Classes_ClassId",
            table: "ExamRooms");

        migrationBuilder.AlterColumn<int>(
            name: "ClassId",
            table: "ExamRooms",
            type: "int",
            nullable: true,
            oldClrType: typeof(int),
            oldType: "int");

        migrationBuilder.AddColumn<int>(
            name: "CenterSeatClassId",
            table: "ExamRooms",
            type: "int",
            nullable: true);

        migrationBuilder.AddColumn<int>(
            name: "LeftSeatClassId",
            table: "ExamRooms",
            type: "int",
            nullable: true);

        migrationBuilder.AddColumn<int>(
            name: "MiddleBenches",
            table: "ExamRooms",
            type: "int",
            nullable: false,
            defaultValue: 0);

        migrationBuilder.AddColumn<int>(
            name: "RightSeatClassId",
            table: "ExamRooms",
            type: "int",
            nullable: true);

        migrationBuilder.CreateIndex(
            name: "IX_ExamRooms_CenterSeatClassId",
            table: "ExamRooms",
            column: "CenterSeatClassId");

        migrationBuilder.CreateIndex(
            name: "IX_ExamRooms_LeftSeatClassId",
            table: "ExamRooms",
            column: "LeftSeatClassId");

        migrationBuilder.CreateIndex(
            name: "IX_ExamRooms_RightSeatClassId",
            table: "ExamRooms",
            column: "RightSeatClassId");

        migrationBuilder.AddForeignKey(
            name: "FK_ExamRooms_Classes_CenterSeatClassId",
            table: "ExamRooms",
            column: "CenterSeatClassId",
            principalTable: "Classes",
            principalColumn: "Id",
            onDelete: ReferentialAction.Restrict);

        migrationBuilder.AddForeignKey(
            name: "FK_ExamRooms_Classes_ClassId",
            table: "ExamRooms",
            column: "ClassId",
            principalTable: "Classes",
            principalColumn: "Id",
            onDelete: ReferentialAction.Restrict);

        migrationBuilder.AddForeignKey(
            name: "FK_ExamRooms_Classes_LeftSeatClassId",
            table: "ExamRooms",
            column: "LeftSeatClassId",
            principalTable: "Classes",
            principalColumn: "Id",
            onDelete: ReferentialAction.Restrict);

        migrationBuilder.AddForeignKey(
            name: "FK_ExamRooms_Classes_RightSeatClassId",
            table: "ExamRooms",
            column: "RightSeatClassId",
            principalTable: "Classes",
            principalColumn: "Id",
            onDelete: ReferentialAction.Restrict);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropForeignKey(
            name: "FK_ExamRooms_Classes_CenterSeatClassId",
            table: "ExamRooms");

        migrationBuilder.DropForeignKey(
            name: "FK_ExamRooms_Classes_ClassId",
            table: "ExamRooms");

        migrationBuilder.DropForeignKey(
            name: "FK_ExamRooms_Classes_LeftSeatClassId",
            table: "ExamRooms");

        migrationBuilder.DropForeignKey(
            name: "FK_ExamRooms_Classes_RightSeatClassId",
            table: "ExamRooms");

        migrationBuilder.DropIndex(
            name: "IX_ExamRooms_CenterSeatClassId",
            table: "ExamRooms");

        migrationBuilder.DropIndex(
            name: "IX_ExamRooms_LeftSeatClassId",
            table: "ExamRooms");

        migrationBuilder.DropIndex(
            name: "IX_ExamRooms_RightSeatClassId",
            table: "ExamRooms");

        migrationBuilder.DropColumn(
            name: "CenterSeatClassId",
            table: "ExamRooms");

        migrationBuilder.DropColumn(
            name: "LeftSeatClassId",
            table: "ExamRooms");

        migrationBuilder.DropColumn(
            name: "MiddleBenches",
            table: "ExamRooms");

        migrationBuilder.DropColumn(
            name: "RightSeatClassId",
            table: "ExamRooms");

        migrationBuilder.AlterColumn<int>(
            name: "ClassId",
            table: "ExamRooms",
            type: "int",
            nullable: false,
            defaultValue: 0,
            oldClrType: typeof(int),
            oldType: "int",
            oldNullable: true);

        migrationBuilder.AddForeignKey(
            name: "FK_ExamRooms_Classes_ClassId",
            table: "ExamRooms",
            column: "ClassId",
            principalTable: "Classes",
            principalColumn: "Id",
            onDelete: ReferentialAction.Cascade);
    }
}
