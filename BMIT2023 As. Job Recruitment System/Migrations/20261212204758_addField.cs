using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace BMIT2023_As._Job_Recruitment_System.Migrations
{
    /// <inheritdoc />
    public partial class addField : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterColumn<DateTime>(
                name: "EndDate",
                table: "Employments",
                type: "datetime2",
                nullable: true,
                oldClrType: typeof(DateTime),
                oldType: "datetime2");

            migrationBuilder.AddColumn<string>(
                name: "JobSeekerId",
                table: "ApplicationDocuments",
                type: "nvarchar(450)",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_ApplicationDocuments_JobSeekerId",
                table: "ApplicationDocuments",
                column: "JobSeekerId");

            migrationBuilder.AddForeignKey(
                name: "FK_ApplicationDocuments_Users_JobSeekerId",
                table: "ApplicationDocuments",
                column: "JobSeekerId",
                principalTable: "Users",
                principalColumn: "Id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_ApplicationDocuments_Users_JobSeekerId",
                table: "ApplicationDocuments");

            migrationBuilder.DropIndex(
                name: "IX_ApplicationDocuments_JobSeekerId",
                table: "ApplicationDocuments");

            migrationBuilder.DropColumn(
                name: "JobSeekerId",
                table: "ApplicationDocuments");

            migrationBuilder.AlterColumn<DateTime>(
                name: "EndDate",
                table: "Employments",
                type: "datetime2",
                nullable: false,
                defaultValue: new DateTime(1, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified),
                oldClrType: typeof(DateTime),
                oldType: "datetime2",
                oldNullable: true);
        }
    }
}
