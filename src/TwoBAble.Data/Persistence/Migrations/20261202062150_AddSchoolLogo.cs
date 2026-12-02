using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TwoBAble.Data.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddSchoolLogo : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "LogoContentType",
                table: "SchoolSettings",
                type: "character varying(100)",
                maxLength: 100,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "LogoFileName",
                table: "SchoolSettings",
                type: "character varying(100)",
                maxLength: 100,
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "LogoContentType",
                table: "SchoolSettings");

            migrationBuilder.DropColumn(
                name: "LogoFileName",
                table: "SchoolSettings");
        }
    }
}
