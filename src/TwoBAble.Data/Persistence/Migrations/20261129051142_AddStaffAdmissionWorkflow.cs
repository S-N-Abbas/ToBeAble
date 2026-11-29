using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TwoBAble.Data.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddStaffAdmissionWorkflow : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateSequence(
                name: "admission_application_number_seq");

            migrationBuilder.CreateSequence(
                name: "student_number_seq");

            migrationBuilder.CreateTable(
                name: "AdmissionApplications",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    ApplicationNumber = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    ApplicationDate = table.Column<DateOnly>(type: "date", nullable: false),
                    AcademicYear = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: true),
                    Status = table.Column<string>(type: "character varying(24)", maxLength: 24, nullable: false),
                    ChildFullName = table.Column<string>(type: "character varying(160)", maxLength: 160, nullable: true),
                    DateOfBirth = table.Column<DateOnly>(type: "date", nullable: true),
                    Gender = table.Column<string>(type: "text", nullable: true),
                    BloodGroup = table.Column<string>(type: "text", nullable: true),
                    Nationality = table.Column<string>(type: "text", nullable: true),
                    Religion = table.Column<string>(type: "text", nullable: true),
                    PrimaryDiagnosis = table.Column<string>(type: "text", nullable: true),
                    OtherDiagnosis = table.Column<string>(type: "text", nullable: true),
                    AssociatedConditions = table.Column<string>(type: "text", nullable: true),
                    DiagnosisDate = table.Column<DateOnly>(type: "date", nullable: true),
                    Severity = table.Column<string>(type: "character varying(24)", maxLength: 24, nullable: true),
                    CurrentTherapies = table.Column<string>(type: "text", nullable: true),
                    CurrentMedications = table.Column<string>(type: "text", nullable: true),
                    AssistiveDevices = table.Column<string>(type: "text", nullable: true),
                    AllergiesAndMedicalAlerts = table.Column<string>(type: "text", nullable: true),
                    EmergencyMedicalInformation = table.Column<string>(type: "text", nullable: true),
                    PreferredHospital = table.Column<string>(type: "text", nullable: true),
                    FatherName = table.Column<string>(type: "character varying(160)", maxLength: 160, nullable: true),
                    FatherOccupation = table.Column<string>(type: "text", nullable: true),
                    FatherMobile = table.Column<string>(type: "text", nullable: true),
                    FatherEmail = table.Column<string>(type: "text", nullable: true),
                    MotherName = table.Column<string>(type: "character varying(160)", maxLength: 160, nullable: true),
                    MotherOccupation = table.Column<string>(type: "text", nullable: true),
                    MotherMobile = table.Column<string>(type: "text", nullable: true),
                    MotherEmail = table.Column<string>(type: "text", nullable: true),
                    HasSeparateLegalGuardian = table.Column<bool>(type: "boolean", nullable: false),
                    GuardianName = table.Column<string>(type: "character varying(160)", maxLength: 160, nullable: true),
                    GuardianRelationship = table.Column<string>(type: "text", nullable: true),
                    GuardianMobile = table.Column<string>(type: "text", nullable: true),
                    GuardianEmail = table.Column<string>(type: "text", nullable: true),
                    ResidentialAddress = table.Column<string>(type: "text", nullable: true),
                    ResidentialCity = table.Column<string>(type: "text", nullable: true),
                    ResidentialProvince = table.Column<string>(type: "text", nullable: true),
                    ResidentialPostalCode = table.Column<string>(type: "text", nullable: true),
                    PermanentAddressSameAsResidential = table.Column<bool>(type: "boolean", nullable: false),
                    PermanentAddress = table.Column<string>(type: "text", nullable: true),
                    PermanentCity = table.Column<string>(type: "text", nullable: true),
                    PermanentProvince = table.Column<string>(type: "text", nullable: true),
                    PermanentPostalCode = table.Column<string>(type: "text", nullable: true),
                    PreferredContactPerson = table.Column<string>(type: "text", nullable: true),
                    PreferredContactNumber = table.Column<string>(type: "text", nullable: true),
                    PreferredCommunicationMode = table.Column<string>(type: "character varying(24)", maxLength: 24, nullable: true),
                    RequestedFeeCategory = table.Column<string>(type: "character varying(24)", maxLength: 24, nullable: false),
                    FamilyIncomeSource = table.Column<string>(type: "text", nullable: true),
                    SupportEvidenceNotes = table.Column<string>(type: "text", nullable: true),
                    SiblingCount = table.Column<int>(type: "integer", nullable: true),
                    SiblingDetails = table.Column<string>(type: "text", nullable: true),
                    HasSiblingAtSchool = table.Column<bool>(type: "boolean", nullable: false),
                    EnrolledSiblingDetails = table.Column<string>(type: "text", nullable: true),
                    PreviousInstitution = table.Column<string>(type: "text", nullable: true),
                    ReasonForLeaving = table.Column<string>(type: "text", nullable: true),
                    DevelopmentalHistory = table.Column<string>(type: "text", nullable: true),
                    BehaviouralConcerns = table.Column<string>(type: "text", nullable: true),
                    MedicalEmergencyConsent = table.Column<bool>(type: "boolean", nullable: false),
                    PhotoVideoConsent = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    TherapistInformationSharingConsent = table.Column<bool>(type: "boolean", nullable: false),
                    InformationDeclaredTrue = table.Column<bool>(type: "boolean", nullable: false),
                    SignatoryName = table.Column<string>(type: "text", nullable: true),
                    DeclarationDate = table.Column<DateOnly>(type: "date", nullable: true),
                    OtherInformation = table.Column<string>(type: "text", nullable: true),
                    InterviewNotes = table.Column<string>(type: "text", nullable: true),
                    AssessmentObservations = table.Column<string>(type: "text", nullable: true),
                    RecommendedClass = table.Column<string>(type: "text", nullable: true),
                    ApprovedFeeCategory = table.Column<string>(type: "character varying(24)", maxLength: 24, nullable: true),
                    FeeDecisionRemarks = table.Column<string>(type: "text", nullable: true),
                    ReviewedByUserId = table.Column<string>(type: "text", nullable: true),
                    ReviewedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    StudentId = table.Column<Guid>(type: "uuid", nullable: true),
                    CreatedByUserId = table.Column<string>(type: "text", nullable: true),
                    CreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AdmissionApplications", x => x.Id);
                    table.ForeignKey(
                        name: "FK_AdmissionApplications_Students_StudentId",
                        column: x => x.StudentId,
                        principalTable: "Students",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "AdmissionDocuments",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    AdmissionApplicationId = table.Column<Guid>(type: "uuid", nullable: false),
                    DocumentType = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                    OriginalFileName = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: false),
                    StorageFileName = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    ContentType = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    FileLength = table.Column<long>(type: "bigint", nullable: false),
                    UploadedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UploadedByUserId = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AdmissionDocuments", x => x.Id);
                    table.ForeignKey(
                        name: "FK_AdmissionDocuments_AdmissionApplications_AdmissionApplicati~",
                        column: x => x.AdmissionApplicationId,
                        principalTable: "AdmissionApplications",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_AdmissionApplications_ApplicationNumber",
                table: "AdmissionApplications",
                column: "ApplicationNumber",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_AdmissionApplications_Status",
                table: "AdmissionApplications",
                column: "Status");

            migrationBuilder.CreateIndex(
                name: "IX_AdmissionApplications_StudentId",
                table: "AdmissionApplications",
                column: "StudentId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_AdmissionDocuments_AdmissionApplicationId",
                table: "AdmissionDocuments",
                column: "AdmissionApplicationId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "AdmissionDocuments");

            migrationBuilder.DropTable(
                name: "AdmissionApplications");

            migrationBuilder.DropSequence(
                name: "admission_application_number_seq");

            migrationBuilder.DropSequence(
                name: "student_number_seq");
        }
    }
}
