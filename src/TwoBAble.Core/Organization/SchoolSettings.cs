using System.ComponentModel.DataAnnotations;

namespace TwoBAble.Core.Organization;

/// <summary>Organization-wide identity and contact information for the school.</summary>
public sealed class SchoolSettings
{
    public const int SingletonId = 1;

    public int Id { get; set; } = SingletonId;

    [Required, StringLength(160)]
    public string DisplayName { get; set; } = "2 B Able";

    [Required, StringLength(200)]
    public string FullLegalName { get; set; } = "2 B Able";

    [StringLength(180)] public string? AddressLine1 { get; set; }
    [StringLength(180)] public string? AddressLine2 { get; set; }
    [StringLength(100)] public string? City { get; set; }
    [StringLength(100)] public string? StateOrProvince { get; set; }
    [StringLength(24)] public string? PostalCode { get; set; }
    [StringLength(100)] public string? Country { get; set; }

    [Phone, StringLength(40)] public string? PrimaryPhone { get; set; }
    [Phone, StringLength(40)] public string? SecondaryPhone { get; set; }
    [EmailAddress, StringLength(254)] public string? EmailAddress { get; set; }
    [Url, StringLength(200)] public string? Website { get; set; }

    [StringLength(100)] public string? RegistrationNumber { get; set; }
    [StringLength(100)] public string? LogoFileName { get; set; }
    [StringLength(100)] public string? LogoContentType { get; set; }
    public DateTime UpdatedAtUtc { get; set; }
}
