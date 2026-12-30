using TwoBAble.Core.Students;

namespace TwoBAble.Core.Admissions;

public sealed class AdmissionApplication
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public required string ApplicationNumber { get; set; }
    public DateOnly ApplicationDate { get; set; }
    public string? AcademicYear { get; set; }
    public AdmissionStatus Status { get; set; } = AdmissionStatus.Draft;
    public int CurrentStep { get; set; } = 1;
    public int CompletedStep { get; set; }

    public string? ChildFullName { get; set; }
    public DateOnly? DateOfBirth { get; set; }
    public string? Gender { get; set; }
    public string? BloodGroup { get; set; }
    public string? Nationality { get; set; }
    public string? Religion { get; set; }

    public string? PrimaryDiagnosis { get; set; }
    public string? OtherDiagnosis { get; set; }
    public string? AssociatedConditions { get; set; }
    public DateOnly? DiagnosisDate { get; set; }
    public DisabilitySeverity? Severity { get; set; }
    public string? CurrentTherapies { get; set; }
    public string? CurrentMedications { get; set; }
    public string? AssistiveDevices { get; set; }
    public string? AllergiesAndMedicalAlerts { get; set; }
    public string? EmergencyMedicalInformation { get; set; }
    public string? PreferredHospital { get; set; }

    public string? FatherName { get; set; }
    public string? FatherOccupation { get; set; }
    public string? FatherMobile { get; set; }
    public string? FatherEmail { get; set; }
    public string? MotherName { get; set; }
    public string? MotherOccupation { get; set; }
    public string? MotherMobile { get; set; }
    public string? MotherEmail { get; set; }
    public bool HasSeparateLegalGuardian { get; set; }
    public string? GuardianName { get; set; }
    public string? GuardianRelationship { get; set; }
    public string? GuardianMobile { get; set; }
    public string? GuardianEmail { get; set; }
    public string? ResidentialAddress { get; set; }
    public string? ResidentialCity { get; set; }
    public string? ResidentialProvince { get; set; }
    public string? ResidentialPostalCode { get; set; }
    public bool PermanentAddressSameAsResidential { get; set; } = true;
    public string? PermanentAddress { get; set; }
    public string? PermanentCity { get; set; }
    public string? PermanentProvince { get; set; }
    public string? PermanentPostalCode { get; set; }
    public string? PreferredContactPerson { get; set; }
    public string? PreferredContactNumber { get; set; }
    public CommunicationMode? PreferredCommunicationMode { get; set; }

    public FeeCategory RequestedFeeCategory { get; set; } = FeeCategory.SelfPaying;
    public string? FamilyIncomeSource { get; set; }
    public string? SupportEvidenceNotes { get; set; }
    public int? SiblingCount { get; set; }
    public string? SiblingDetails { get; set; }
    public bool HasSiblingAtSchool { get; set; }
    public string? EnrolledSiblingDetails { get; set; }

    public string? PreviousInstitution { get; set; }
    public string? ReasonForLeaving { get; set; }
    public string? DevelopmentalHistory { get; set; }
    public string? BehaviouralConcerns { get; set; }

    public bool MedicalEmergencyConsent { get; set; }
    public MediaConsent PhotoVideoConsent { get; set; } = MediaConsent.No;
    public bool TherapistInformationSharingConsent { get; set; }
    public bool InformationDeclaredTrue { get; set; }
    public string? SignatoryName { get; set; }
    public DateOnly? DeclarationDate { get; set; }
    public string? OtherInformation { get; set; }

    public string? InterviewNotes { get; set; }
    public string? AssessmentObservations { get; set; }
    public string? RecommendedClass { get; set; }
    public FeeCategory? ApprovedFeeCategory { get; set; }
    public string? FeeDecisionRemarks { get; set; }
    public string? ReviewedByUserId { get; set; }
    public DateTime? ReviewedAtUtc { get; set; }

    public Guid? StudentId { get; set; }
    public Student? Student { get; set; }
    public string? CreatedByUserId { get; set; }
    public DateTime CreatedAtUtc { get; set; }
    public DateTime UpdatedAtUtc { get; set; }
    public ICollection<AdmissionDocument> Documents { get; } = new List<AdmissionDocument>();
}

public sealed class AdmissionDocument
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid AdmissionApplicationId { get; set; }
    public AdmissionDocumentType DocumentType { get; set; }
    public required string OriginalFileName { get; set; }
    public required string StorageFileName { get; set; }
    public required string ContentType { get; set; }
    public long FileLength { get; set; }
    public DateTime UploadedAtUtc { get; set; }
    public string? UploadedByUserId { get; set; }
    public AdmissionApplication AdmissionApplication { get; set; } = null!;
}
