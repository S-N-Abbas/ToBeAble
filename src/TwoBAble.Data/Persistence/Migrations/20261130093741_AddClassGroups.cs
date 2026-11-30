using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TwoBAble.Data.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddClassGroups : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "ClassGroups",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Name = table.Column<string>(type: "character varying(120)", maxLength: 120, nullable: false),
                    AcademicYear = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    Type = table.Column<string>(type: "character varying(24)", maxLength: 24, nullable: false),
                    LeadTeacherId = table.Column<Guid>(type: "uuid", nullable: true),
                    Capacity = table.Column<int>(type: "integer", nullable: true),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false),
                    Notes = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: true),
                    CreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ClassGroups", x => x.Id);
                    table.CheckConstraint("CK_ClassGroups_Capacity_Positive", "\"Capacity\" IS NULL OR \"Capacity\" > 0");
                    table.ForeignKey(
                        name: "FK_ClassGroups_StaffMembers_LeadTeacherId",
                        column: x => x.LeadTeacherId,
                        principalTable: "StaffMembers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.SetNull);
                });

            migrationBuilder.CreateTable(
                name: "StudentClassPlacements",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    StudentId = table.Column<Guid>(type: "uuid", nullable: false),
                    ClassGroupId = table.Column<Guid>(type: "uuid", nullable: false),
                    StartDate = table.Column<DateOnly>(type: "date", nullable: false),
                    EndDate = table.Column<DateOnly>(type: "date", nullable: true),
                    Notes = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_StudentClassPlacements", x => x.Id);
                    table.CheckConstraint("CK_StudentClassPlacements_DateRange", "\"EndDate\" IS NULL OR \"EndDate\" >= \"StartDate\"");
                    table.ForeignKey(
                        name: "FK_StudentClassPlacements_ClassGroups_ClassGroupId",
                        column: x => x.ClassGroupId,
                        principalTable: "ClassGroups",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_StudentClassPlacements_Students_StudentId",
                        column: x => x.StudentId,
                        principalTable: "Students",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_ClassGroups_AcademicYear_Name",
                table: "ClassGroups",
                columns: new[] { "AcademicYear", "Name" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ClassGroups_IsActive",
                table: "ClassGroups",
                column: "IsActive");

            migrationBuilder.CreateIndex(
                name: "IX_ClassGroups_LeadTeacherId",
                table: "ClassGroups",
                column: "LeadTeacherId");

            migrationBuilder.CreateIndex(
                name: "IX_StudentClassPlacements_ClassGroupId_EndDate",
                table: "StudentClassPlacements",
                columns: new[] { "ClassGroupId", "EndDate" });

            migrationBuilder.CreateIndex(
                name: "IX_StudentClassPlacements_StudentId_EndDate",
                table: "StudentClassPlacements",
                columns: new[] { "StudentId", "EndDate" },
                unique: true,
                filter: "\"EndDate\" IS NULL");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "StudentClassPlacements");

            migrationBuilder.DropTable(
                name: "ClassGroups");
        }
    }
}
