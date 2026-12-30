using System.ComponentModel.DataAnnotations;
using System.Reflection;
using TwoBAble.Core.Admissions;

namespace TwoBAble.Web.Infrastructure;

public sealed record AdmissionPrintDocument(AdmissionApplication? Application, string? ChildPhotoDataUrl = null)
{
    public bool IsBlank => Application is null;
}

public sealed record AdmissionPrintField(
    string Label, string? Value = null, int Lines = 1,
    IReadOnlyList<string>? Choices = null, bool Checklist = false);

public sealed record AdmissionPrintSection(string Title, IReadOnlyList<AdmissionPrintField> Fields, bool OfficeOnly = false);

public static class AdmissionPrintContent
{
    public static IReadOnlyList<AdmissionPrintSection> Build(AdmissionApplication? app)
    {
        static string? Date(DateOnly? date) => date?.ToString("dd MMM yyyy");
        static string? Age(DateOnly? birthDate)
        {
            if (birthDate is not { } dob) return null;
            var today = DateOnly.FromDateTime(DateTime.Today);
            var years = today.Year - dob.Year;
            if (dob > today.AddYears(-years)) years--;
            return years >= 0 ? years.ToString() : null;
        }
        static string? Display<T>(T? value) where T : struct, Enum =>
            value is { } item
                ? typeof(T).GetMember(item.ToString()).FirstOrDefault()?.GetCustomAttribute<DisplayAttribute>()?.GetName() ?? item.ToString()
                : null;
        static string? YesNo(bool? value) => value is null ? null : value.Value ? "Yes" : "No";
        static AdmissionPrintField F(string label, string? value = null, int lines = 1) => new(label, value, lines);
        static AdmissionPrintField C(string label, string? value, params string[] choices) => new(label, value, 1, choices);
        AdmissionPrintField Document(string label, AdmissionDocumentType type) =>
            new(label, app is null ? null : string.Join(", ", app.Documents.Where(x => x.DocumentType == type).Select(x => x.OriginalFileName)), Checklist: true);

        return
        [
            new("Admission and office details",
            [
                F("Application number", app?.ApplicationNumber),
                F("Application date", Date(app?.ApplicationDate)),
                F("Academic year / session", app?.AcademicYear),
                F("Form status", Display(app?.Status)),
                F("Student ID", app?.Student?.StudentNumber)
            ]),
            new("1. Child's details",
            [
                F("Full name as per official documents", app?.ChildFullName),
                F("Date of birth", Date(app?.DateOfBirth)),
                F("Age", Age(app?.DateOfBirth)),
                C("Gender", app?.Gender, "Female", "Male", "Other", "Prefer not to say"),
                C("Blood group (optional)", app?.BloodGroup, "A+", "A-", "B+", "B-", "AB+", "AB-", "O+", "O-"),
                F("Nationality / citizenship", app?.Nationality),
                F("Religion (optional, only if required by school policy)", app?.Religion)
            ]),
            new("2. Special needs and medical information",
            [
                F("Primary diagnosis / disability category", app?.PrimaryDiagnosis),
                F("Other diagnosis / details", app?.OtherDiagnosis, 2),
                F("Secondary or associated conditions", app?.AssociatedConditions, 2),
                F("Date of diagnosis (if known)", Date(app?.DiagnosisDate)),
                C("Severity (if applicable)", Display(app?.Severity), "Mild", "Moderate", "Severe", "Profound"),
                F("Current therapies", app?.CurrentTherapies, 2),
                F("Current medications", app?.CurrentMedications, 2),
                F("Assistive devices used", app?.AssistiveDevices, 2),
                F("Allergies or medical alerts", app?.AllergiesAndMedicalAlerts, 2),
                F("Emergency medical information", app?.EmergencyMedicalInformation, 2),
                F("Hospital preference (if any)", app?.PreferredHospital)
            ]),
            new("3. Parent and guardian details",
            [
                F("Father · Full name", app?.FatherName), F("Father · Occupation", app?.FatherOccupation),
                F("Father · Mobile", app?.FatherMobile), F("Father · Email", app?.FatherEmail),
                F("Mother · Full name", app?.MotherName), F("Mother · Occupation", app?.MotherOccupation),
                F("Mother · Mobile", app?.MotherMobile), F("Mother · Email", app?.MotherEmail),
                C("A legal guardian is different from the parents", YesNo(app?.HasSeparateLegalGuardian), "Yes", "No"),
                F("Legal guardian name", app?.GuardianName), F("Relationship", app?.GuardianRelationship),
                F("Guardian mobile", app?.GuardianMobile), F("Guardian email", app?.GuardianEmail)
            ]),
            new("4. Family, address and fee category",
            [
                F("Residential address", app?.ResidentialAddress, 2), F("City", app?.ResidentialCity),
                F("State / province", app?.ResidentialProvince), F("Postal code", app?.ResidentialPostalCode),
                C("Permanent address is the same as residential address", YesNo(app?.PermanentAddressSameAsResidential), "Yes", "No"),
                F("Permanent address (if different)", app?.PermanentAddress, 2), F("Permanent city", app?.PermanentCity),
                F("Permanent state / province", app?.PermanentProvince), F("Permanent postal code", app?.PermanentPostalCode),
                F("Preferred contact person", app?.PreferredContactPerson), F("Preferred contact number", app?.PreferredContactNumber),
                C("Preferred communication mode", Display(app?.PreferredCommunicationMode), "WhatsApp", "SMS", "Email", "Phone Call"),
                C("Requested fee category", Display(app?.RequestedFeeCategory), "Self-Paying", "Partially Supported", "Fully Supported"),
                F("Family income source (for supported categories)", app?.FamilyIncomeSource, 2),
                F("Income / support evidence notes", app?.SupportEvidenceNotes, 2)
            ]),
            new("5. Siblings",
            [
                F("Number of siblings", app?.SiblingCount?.ToString()), F("Sibling details", app?.SiblingDetails, 3),
                C("A sibling is already studying at 2 B Able", YesNo(app?.HasSiblingAtSchool), "Yes", "No"),
                F("Sibling name / class at this school", app?.EnrolledSiblingDetails)
            ]),
            new("6. Educational and developmental history",
            [
                F("Previous school, daycare or therapy centre", app?.PreviousInstitution),
                F("Reason for leaving", app?.ReasonForLeaving, 2),
                F("Developmental milestones / areas of concern", app?.DevelopmentalHistory, 3),
                F("Behavioural concerns school should know about", app?.BehaviouralConcerns, 3),
                F("Any other information the school should know", app?.OtherInformation, 3)
            ]),
            new("7. Consents and declaration",
            [
                C("I consent to emergency medical treatment for my child when I cannot be reached.", YesNo(app?.MedicalEmergencyConsent), "Yes", "No"),
                C("Photo / video consent", Display(app?.PhotoVideoConsent), "No", "Internal School Use", "Public Promotion"),
                C("I consent to sharing relevant information with the child's therapists / specialists.", YesNo(app?.TherapistInformationSharingConsent), "Yes", "No"),
                C("I declare that the information provided is true.", YesNo(app?.InformationDeclaredTrue), "Yes", "No"),
                F("Parent / guardian signature name", app?.SignatoryName),
                F("Parent / guardian signature"), F("Signature date", Date(app?.DeclarationDate))
            ]),
            new("8. Documents",
            [
                Document("Child photograph", AdmissionDocumentType.ChildPhotograph),
                Document("Birth certificate / proof of age", AdmissionDocumentType.BirthCertificate),
                Document("Disability certificate / medical reports", AdmissionDocumentType.DisabilityOrMedicalReport),
                Document("Proof of address", AdmissionDocumentType.AddressProof),
                Document("Income proof (required for partial/full support)", AdmissionDocumentType.IncomeProof),
                Document("Previous school record / leaving certificate", AdmissionDocumentType.PreviousSchoolRecord),
                Document("Immunisation record", AdmissionDocumentType.ImmunisationRecord)
            ]),
            new("9. Office use only",
            [
                F("Interview notes", app?.InterviewNotes, 3), F("Assessment observations", app?.AssessmentObservations, 3),
                F("Recommended class / group", app?.RecommendedClass), F("Approved fee category", Display(app?.ApprovedFeeCategory)),
                F("Fee decision remarks", app?.FeeDecisionRemarks, 2), F("Reviewed on", app?.ReviewedAtUtc?.ToLocalTime().ToString("dd MMM yyyy"))
            ], true)
        ];
    }
}
