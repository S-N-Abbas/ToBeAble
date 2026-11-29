using System.ComponentModel.DataAnnotations;

namespace TwoBAble.Core.Staff;

public enum StaffRole
{
    Teacher,
    [Display(Name = "Special Educator")] SpecialEducator,
    Therapist,
    Caregiver,
    [Display(Name = "Office Staff")] OfficeStaff,
    [Display(Name = "Support Worker")] SupportWorker,
    [Display(Name = "Maintenance Worker")] MaintenanceWorker,
    Other
}

public enum StaffStatus { Active, [Display(Name = "On Leave")] OnLeave, Former }
public enum PayBasis { Monthly, Daily, Hourly, Contract }
public enum WagePaymentMethod { Cash, [Display(Name = "Bank Transfer")] BankTransfer, Cheque, Other }
