using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace NADRMS.Migrations;

/// <inheritdoc />
public partial class _20261224113658_AddSubjectPaperGroup : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropForeignKey(
            name: "FK_ExamRooms_Classes_ClassId",
            table: "ExamRooms");

        migrationBuilder.DropIndex(
            name: "IX_ExamRooms_ClassId",
            table: "ExamRooms");

        migrationBuilder.DropColumn(
            name: "CreatedAt",
            table: "Subjects");

        migrationBuilder.DropColumn(
            name: "CreatedBy",
            table: "Subjects");

        migrationBuilder.DropColumn(
            name: "UpdatedAt",
            table: "Subjects");

        migrationBuilder.DropColumn(
            name: "UpdatedBy",
            table: "Subjects");

        migrationBuilder.DropColumn(
            name: "ClassId",
            table: "ExamRooms");

        migrationBuilder.DropColumn(
            name: "MiddleBenches",
            table: "ExamRooms");

        migrationBuilder.AddColumn<string>(
            name: "PaperGroup",
            table: "Subjects",
            type: "nvarchar(100)",
            maxLength: 100,
            nullable: true);

        migrationBuilder.AddColumn<int>(
            name: "PaperNo",
            table: "Subjects",
            type: "int",
            nullable: false,
            defaultValue: 0);

        migrationBuilder.AddColumn<string>(
            name: "SubjectCode",
            table: "Subjects",
            type: "nvarchar(10)",
            maxLength: 10,
            nullable: true);

        migrationBuilder.AlterColumn<string>(
            name: "RoomName",
            table: "ExamRooms",
            type: "nvarchar(50)",
            maxLength: 50,
            nullable: false,
            oldClrType: typeof(string),
            oldType: "nvarchar(100)",
            oldMaxLength: 100);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn(
            name: "PaperGroup",
            table: "Subjects");

        migrationBuilder.DropColumn(
            name: "PaperNo",
            table: "Subjects");

        migrationBuilder.DropColumn(
            name: "SubjectCode",
            table: "Subjects");

        migrationBuilder.AddColumn<DateTime>(
            name: "CreatedAt",
            table: "Subjects",
            type: "datetime2",
            nullable: true);

        migrationBuilder.AddColumn<string>(
            name: "CreatedBy",
            table: "Subjects",
            type: "nvarchar(max)",
            nullable: true);

        migrationBuilder.AddColumn<DateTime>(
            name: "UpdatedAt",
            table: "Subjects",
            type: "datetime2",
            nullable: true);

        migrationBuilder.AddColumn<string>(
            name: "UpdatedBy",
            table: "Subjects",
            type: "nvarchar(max)",
            nullable: true);

        migrationBuilder.AlterColumn<string>(
            name: "RoomName",
            table: "ExamRooms",
            type: "nvarchar(100)",
            maxLength: 100,
            nullable: false,
            oldClrType: typeof(string),
            oldType: "nvarchar(50)",
            oldMaxLength: 50);

        migrationBuilder.AddColumn<int>(
            name: "ClassId",
            table: "ExamRooms",
            type: "int",
            nullable: true);

        migrationBuilder.AddColumn<int>(
            name: "MiddleBenches",
            table: "ExamRooms",
            type: "int",
            nullable: false,
            defaultValue: 0);

        migrationBuilder.CreateIndex(
            name: "IX_ExamRooms_ClassId",
            table: "ExamRooms",
            column: "ClassId");

        migrationBuilder.AddForeignKey(
            name: "FK_ExamRooms_Classes_ClassId",
            table: "ExamRooms",
            column: "ClassId",
            principalTable: "Classes",
            principalColumn: "Id",
            onDelete: ReferentialAction.Restrict);
    }
}
