namespace TwoBAble.Web.Infrastructure;

public static class AdmissionWizard
{
    public static readonly string[] Steps =
    [
        "1. Child's details",
        "2. Special needs and medical information",
        "3. Parent and guardian details",
        "4. Family, address and fee category",
        "5. Siblings",
        "6. Educational and developmental history",
        "7. Consents and declaration",
        "8. Documents",
        "Review and submit"
    ];

    public const int ReviewStep = 9;
}
