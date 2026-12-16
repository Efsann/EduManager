using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EduManager.DataAccess.Migrations
{
    /// <inheritdoc />
    public partial class SchoolPlanning : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Grades_StudentId_AssignmentId_Date_Type",
                table: "Grades");

            migrationBuilder.AddColumn<DateOnly>(
                name: "EmployedOn",
                table: "Teachers",
                type: "date",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Specialization",
                table: "Teachers",
                type: "nvarchar(120)",
                maxLength: 120,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Notes",
                table: "Students",
                type: "nvarchar(2000)",
                maxLength: 2000,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "RegistrationNumber",
                table: "Students",
                type: "nvarchar(30)",
                maxLength: 30,
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "CourseworkId",
                table: "Grades",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Notes",
                table: "Grades",
                type: "nvarchar(500)",
                maxLength: 500,
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "RawScore",
                table: "Grades",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Title",
                table: "Grades",
                type: "nvarchar(130)",
                maxLength: 130,
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "Archived",
                table: "Books",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<int>(
                name: "PublicationYear",
                table: "Books",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Notes",
                table: "Attendance",
                type: "nvarchar(500)",
                maxLength: 500,
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "AuthorId",
                table: "Announcements",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "ClassId",
                table: "Announcements",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<DateOnly>(
                name: "ExpiresOn",
                table: "Announcements",
                type: "date",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "Coursework",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Kind = table.Column<int>(type: "int", nullable: false),
                    AssignmentId = table.Column<int>(type: "int", nullable: false),
                    Title = table.Column<string>(type: "nvarchar(130)", maxLength: 130, nullable: false),
                    Description = table.Column<string>(type: "nvarchar(2500)", maxLength: 2500, nullable: false),
                    Date = table.Column<DateOnly>(type: "date", nullable: false),
                    StartMinute = table.Column<int>(type: "int", nullable: false),
                    Duration = table.Column<int>(type: "int", nullable: false),
                    Classroom = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false),
                    Maximum = table.Column<int>(type: "int", nullable: false),
                    Cancelled = table.Column<bool>(type: "bit", nullable: false),
                    FileName = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    Document = table.Column<byte[]>(type: "varbinary(max)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Coursework", x => x.Id);
                    table.CheckConstraint("CK_Work_Range", "[Maximum] BETWEEN 1 AND 1000 AND ([Kind] = 1 OR ([Kind] = 0 AND [StartMinute] >= 0 AND [Duration] BETWEEN 5 AND 240 AND [StartMinute] + [Duration] <= 1440))");
                    table.ForeignKey(
                        name: "FK_Coursework_TeachingAssignments_AssignmentId",
                        column: x => x.AssignmentId,
                        principalTable: "TeachingAssignments",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ReadReceipts",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    UserId = table.Column<int>(type: "int", nullable: false),
                    Key = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: false),
                    ReadUtc = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ReadReceipts", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ReadReceipts_Users_UserId",
                        column: x => x.UserId,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "SchoolEvents",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Title = table.Column<string>(type: "nvarchar(130)", maxLength: 130, nullable: false),
                    Description = table.Column<string>(type: "nvarchar(2500)", maxLength: 2500, nullable: false),
                    Category = table.Column<int>(type: "int", nullable: false),
                    Audience = table.Column<int>(type: "int", nullable: false),
                    Start = table.Column<DateOnly>(type: "date", nullable: false),
                    End = table.Column<DateOnly>(type: "date", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SchoolEvents", x => x.Id);
                    table.CheckConstraint("CK_Event_Dates", "[Start] <= [End]");
                });

            migrationBuilder.CreateTable(
                name: "SchoolProfiles",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Address = table.Column<string>(type: "nvarchar(250)", maxLength: 250, nullable: false),
                    Contact = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    ReportHeader = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Year = table.Column<int>(type: "int", nullable: false),
                    Term = table.Column<int>(type: "int", nullable: false),
                    Language = table.Column<string>(type: "nvarchar(2)", maxLength: 2, nullable: false),
                    Dark = table.Column<bool>(type: "bit", nullable: false),
                    Logo = table.Column<byte[]>(type: "varbinary(max)", nullable: true),
                    Satisfactory = table.Column<int>(type: "int", nullable: false),
                    Good = table.Column<int>(type: "int", nullable: false),
                    Excellent = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SchoolProfiles", x => x.Id);
                    table.CheckConstraint("CK_School_Grades", "[Satisfactory] > 0 AND [Satisfactory] < [Good] AND [Good] < [Excellent] AND [Excellent] <= 100");
                });

            migrationBuilder.CreateTable(
                name: "Completions",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    CourseworkId = table.Column<int>(type: "int", nullable: false),
                    StudentId = table.Column<int>(type: "int", nullable: false),
                    Date = table.Column<DateOnly>(type: "date", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Completions", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Completions_Coursework_CourseworkId",
                        column: x => x.CourseworkId,
                        principalTable: "Coursework",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Completions_Students_StudentId",
                        column: x => x.StudentId,
                        principalTable: "Students",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.Sql("UPDATE [Students] SET [RegistrationNumber] = CONCAT(N'V1-', [Id]) WHERE [RegistrationNumber] IS NULL");

            migrationBuilder.CreateIndex(
                name: "IX_Students_RegistrationNumber",
                table: "Students",
                column: "RegistrationNumber",
                unique: true,
                filter: "[RegistrationNumber] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_Grades_CourseworkId",
                table: "Grades",
                column: "CourseworkId");

            migrationBuilder.CreateIndex(
                name: "IX_Grades_StudentId_AssignmentId_Date_Type",
                table: "Grades",
                columns: new[] { "StudentId", "AssignmentId", "Date", "Type" },
                unique: true,
                filter: "[CourseworkId] IS NULL");

            migrationBuilder.CreateIndex(
                name: "IX_Grades_StudentId_CourseworkId",
                table: "Grades",
                columns: new[] { "StudentId", "CourseworkId" },
                unique: true,
                filter: "[CourseworkId] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_Announcements_AuthorId",
                table: "Announcements",
                column: "AuthorId");

            migrationBuilder.CreateIndex(
                name: "IX_Announcements_ClassId",
                table: "Announcements",
                column: "ClassId");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Notice_Expiry",
                table: "Announcements",
                sql: "[ExpiresOn] IS NULL OR [ExpiresOn] >= [PublishedOn]");

            migrationBuilder.CreateIndex(
                name: "IX_Completions_CourseworkId",
                table: "Completions",
                column: "CourseworkId");

            migrationBuilder.CreateIndex(
                name: "IX_Completions_StudentId_CourseworkId",
                table: "Completions",
                columns: new[] { "StudentId", "CourseworkId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Coursework_AssignmentId_Kind_Date_Title",
                table: "Coursework",
                columns: new[] { "AssignmentId", "Kind", "Date", "Title" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Coursework_Date_Cancelled",
                table: "Coursework",
                columns: new[] { "Date", "Cancelled" });

            migrationBuilder.CreateIndex(
                name: "IX_ReadReceipts_UserId_Key",
                table: "ReadReceipts",
                columns: new[] { "UserId", "Key" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_SchoolEvents_Start_End",
                table: "SchoolEvents",
                columns: new[] { "Start", "End" });

            migrationBuilder.AddForeignKey(
                name: "FK_Announcements_Classes_ClassId",
                table: "Announcements",
                column: "ClassId",
                principalTable: "Classes",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_Announcements_Users_AuthorId",
                table: "Announcements",
                column: "AuthorId",
                principalTable: "Users",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_Grades_Coursework_CourseworkId",
                table: "Grades",
                column: "CourseworkId",
                principalTable: "Coursework",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Announcements_Classes_ClassId",
                table: "Announcements");

            migrationBuilder.DropForeignKey(
                name: "FK_Announcements_Users_AuthorId",
                table: "Announcements");

            migrationBuilder.DropForeignKey(
                name: "FK_Grades_Coursework_CourseworkId",
                table: "Grades");

            migrationBuilder.DropTable(
                name: "Completions");

            migrationBuilder.DropTable(
                name: "ReadReceipts");

            migrationBuilder.DropTable(
                name: "SchoolEvents");

            migrationBuilder.DropTable(
                name: "SchoolProfiles");

            migrationBuilder.DropTable(
                name: "Coursework");

            migrationBuilder.DropIndex(
                name: "IX_Students_RegistrationNumber",
                table: "Students");

            migrationBuilder.DropIndex(
                name: "IX_Grades_CourseworkId",
                table: "Grades");

            migrationBuilder.DropIndex(
                name: "IX_Grades_StudentId_AssignmentId_Date_Type",
                table: "Grades");

            migrationBuilder.DropIndex(
                name: "IX_Grades_StudentId_CourseworkId",
                table: "Grades");

            migrationBuilder.DropIndex(
                name: "IX_Announcements_AuthorId",
                table: "Announcements");

            migrationBuilder.DropIndex(
                name: "IX_Announcements_ClassId",
                table: "Announcements");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Notice_Expiry",
                table: "Announcements");

            migrationBuilder.DropColumn(
                name: "EmployedOn",
                table: "Teachers");

            migrationBuilder.DropColumn(
                name: "Specialization",
                table: "Teachers");

            migrationBuilder.DropColumn(
                name: "Notes",
                table: "Students");

            migrationBuilder.DropColumn(
                name: "RegistrationNumber",
                table: "Students");

            migrationBuilder.DropColumn(
                name: "CourseworkId",
                table: "Grades");

            migrationBuilder.DropColumn(
                name: "Notes",
                table: "Grades");

            migrationBuilder.DropColumn(
                name: "RawScore",
                table: "Grades");

            migrationBuilder.DropColumn(
                name: "Title",
                table: "Grades");

            migrationBuilder.DropColumn(
                name: "Archived",
                table: "Books");

            migrationBuilder.DropColumn(
                name: "PublicationYear",
                table: "Books");

            migrationBuilder.DropColumn(
                name: "Notes",
                table: "Attendance");

            migrationBuilder.DropColumn(
                name: "AuthorId",
                table: "Announcements");

            migrationBuilder.DropColumn(
                name: "ClassId",
                table: "Announcements");

            migrationBuilder.DropColumn(
                name: "ExpiresOn",
                table: "Announcements");

            migrationBuilder.CreateIndex(
                name: "IX_Grades_StudentId_AssignmentId_Date_Type",
                table: "Grades",
                columns: new[] { "StudentId", "AssignmentId", "Date", "Type" },
                unique: true);
        }
    }
}
