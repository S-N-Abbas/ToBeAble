using System.ComponentModel.DataAnnotations;

namespace TwoBAble.Core.Operations;

public enum ExpenseCategory
{
    Utilities,
    [Display(Name = "Food and Meals")] FoodAndMeals,
    [Display(Name = "Learning Materials")] LearningMaterials,
    [Display(Name = "Medical Supplies")] MedicalSupplies,
    Transport,
    [Display(Name = "Repairs and Maintenance")] RepairsAndMaintenance,
    Equipment,
    [Display(Name = "Office Supplies")] OfficeSupplies,
    [Display(Name = "Professional Services")] ProfessionalServices,
    Other
}

public enum ExpensePaymentMethod { Cash, [Display(Name = "Bank Transfer")] BankTransfer, Cheque, Card, Other }
public enum MaintenanceCategory { Building, Electrical, Plumbing, Equipment, Vehicle, Safety, Grounds, Other }
public enum MaintenancePriority { Low, Normal, High, Urgent }
public enum MaintenanceStatus { Reported, Scheduled, [Display(Name = "In Progress")] InProgress, Completed, Cancelled }
