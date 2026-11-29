using System.ComponentModel.DataAnnotations;

namespace TwoBAble.Core.Students;

public enum StudentFeeEntryType { Charge, Payment }
public enum FeePaymentMethod { Cash, [Display(Name = "Bank Transfer")] BankTransfer, Cheque, Other }
