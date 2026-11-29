using System.ComponentModel.DataAnnotations;

namespace TwoBAble.Core.Admissions;

public enum AdmissionStatus { Draft, Submitted, [Display(Name = "Under Review")] UnderReview, Approved, Waitlisted, Rejected }
public enum FeeCategory { [Display(Name = "Self-Paying")] SelfPaying, [Display(Name = "Partially Supported")] PartiallySupported, [Display(Name = "Fully Supported")] FullySupported }
public enum DisabilitySeverity { Mild, Moderate, Severe, Profound }
public enum MediaConsent { No, [Display(Name = "Internal School Use")] InternalSchoolUse, [Display(Name = "Public Promotion")] PublicPromotion }
public enum CommunicationMode { WhatsApp, SMS, Email, [Display(Name = "Phone Call")] PhoneCall }
public enum AdmissionDocumentType { [Display(Name = "Child Photograph")] ChildPhotograph, [Display(Name = "Birth Certificate")] BirthCertificate, [Display(Name = "Disability or Medical Report")] DisabilityOrMedicalReport, [Display(Name = "Address Proof")] AddressProof, [Display(Name = "Income Proof")] IncomeProof, [Display(Name = "Previous School Record")] PreviousSchoolRecord, [Display(Name = "Immunisation Record")] ImmunisationRecord }
