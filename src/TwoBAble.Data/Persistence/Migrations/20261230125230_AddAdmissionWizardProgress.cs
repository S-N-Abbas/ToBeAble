using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TwoBAble.Data.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddAdmissionWizardProgress : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "CompletedStep",
                table: "AdmissionApplications",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "CurrentStep",
                table: "AdmissionApplications",
                type: "integer",
                nullable: false,
                defaultValue: 1);

            // Existing admissions were entered on the original single-page form.
            // Open drafts at review so staff can check and complete missing fields.
            migrationBuilder.Sql(
                """UPDATE "AdmissionApplications" SET "CompletedStep" = 8, "CurrentStep" = 9;""");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "CompletedStep",
                table: "AdmissionApplications");

            migrationBuilder.DropColumn(
                name: "CurrentStep",
                table: "AdmissionApplications");
        }
    }
}
