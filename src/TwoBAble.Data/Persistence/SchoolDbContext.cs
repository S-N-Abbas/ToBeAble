using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using TwoBAble.Core.Admissions;
using TwoBAble.Core.Students;
using TwoBAble.Core.Staff;
using TwoBAble.Core.Operations;
using TwoBAble.Core.Organization;
using TwoBAble.Core.Meetings;
using TwoBAble.Data.Identity;

namespace TwoBAble.Data.Persistence;

public sealed class SchoolDbContext(DbContextOptions<SchoolDbContext> options)
    : IdentityDbContext<ApplicationUser>(options)
{
    public DbSet<Student> Students => Set<Student>();
    public DbSet<SchoolSettings> SchoolSettings => Set<SchoolSettings>();
    public DbSet<ClassGroup> ClassGroups => Set<ClassGroup>();
    public DbSet<StudentClassPlacement> StudentClassPlacements => Set<StudentClassPlacement>();
    public DbSet<StaffMember> StaffMembers => Set<StaffMember>();
    public DbSet<WagePayment> WagePayments => Set<WagePayment>();
    public DbSet<ExpenseEntry> ExpenseEntries => Set<ExpenseEntry>();
    public DbSet<ExpenseAttachment> ExpenseAttachments => Set<ExpenseAttachment>();
    public DbSet<MaintenanceWorkOrder> MaintenanceWorkOrders => Set<MaintenanceWorkOrder>();
    public DbSet<StudentContact> StudentContacts => Set<StudentContact>();
    public DbSet<StudentFeeEntry> StudentFeeEntries => Set<StudentFeeEntry>();
    public DbSet<StudentProgressEntry> StudentProgressEntries => Set<StudentProgressEntry>();
    public DbSet<AdmissionApplication> AdmissionApplications => Set<AdmissionApplication>();
    public DbSet<AdmissionDocument> AdmissionDocuments => Set<AdmissionDocument>();
    public DbSet<OfficialMeeting> OfficialMeetings => Set<OfficialMeeting>();
    public DbSet<MeetingAttendee> MeetingAttendees => Set<MeetingAttendee>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);
        builder.Entity<SchoolSettings>(entity =>
        {
            entity.HasKey(x => x.Id);
            entity.Property(x => x.DisplayName).HasMaxLength(160).IsRequired();
            entity.Property(x => x.FullLegalName).HasMaxLength(200).IsRequired();
            entity.Property(x => x.AddressLine1).HasMaxLength(180);
            entity.Property(x => x.AddressLine2).HasMaxLength(180);
            entity.Property(x => x.City).HasMaxLength(100);
            entity.Property(x => x.StateOrProvince).HasMaxLength(100);
            entity.Property(x => x.PostalCode).HasMaxLength(24);
            entity.Property(x => x.Country).HasMaxLength(100);
            entity.Property(x => x.PrimaryPhone).HasMaxLength(40);
            entity.Property(x => x.SecondaryPhone).HasMaxLength(40);
            entity.Property(x => x.EmailAddress).HasMaxLength(254);
            entity.Property(x => x.Website).HasMaxLength(200);
            entity.Property(x => x.RegistrationNumber).HasMaxLength(100);
            entity.Property(x => x.LogoFileName).HasMaxLength(100);
            entity.Property(x => x.LogoContentType).HasMaxLength(100);
        });
        builder.HasSequence<long>("admission_application_number_seq");
        builder.HasSequence<long>("student_number_seq");
        builder.HasSequence<long>("fee_receipt_number_seq");
        builder.HasSequence<long>("staff_number_seq");
        builder.HasSequence<long>("wage_voucher_number_seq");
        builder.HasSequence<long>("expense_number_seq");
        builder.HasSequence<long>("maintenance_work_order_number_seq");
        builder.HasSequence<long>("meeting_record_number_seq");

        builder.Entity<Student>(entity =>
        {
            entity.HasKey(x => x.Id);
            entity.HasIndex(x => x.StudentNumber).IsUnique();
            entity.Property(x => x.StudentNumber).HasMaxLength(32).IsRequired();
            entity.Property(x => x.FullName).HasMaxLength(160).IsRequired();
            entity.Property(x => x.PreferredName).HasMaxLength(100);
            entity.Property(x => x.Status).HasConversion<string>().HasMaxLength(24);
            entity.HasMany(x => x.Contacts).WithOne(x => x.Student).HasForeignKey(x => x.StudentId).OnDelete(DeleteBehavior.Restrict);
            entity.HasMany(x => x.FeeEntries).WithOne(x => x.Student).HasForeignKey(x => x.StudentId).OnDelete(DeleteBehavior.Restrict);
            entity.HasMany(x => x.ProgressEntries).WithOne(x => x.Student).HasForeignKey(x => x.StudentId).OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<StudentContact>(entity =>
        {
            entity.HasKey(x => x.Id);
            entity.HasIndex(x => x.StudentId);
            entity.Property(x => x.FullName).HasMaxLength(160).IsRequired();
            entity.Property(x => x.Relationship).HasMaxLength(80).IsRequired();
            entity.Property(x => x.PhoneNumber).HasMaxLength(40).IsRequired();
            entity.Property(x => x.EmailAddress).HasMaxLength(254);
        });

        builder.Entity<ClassGroup>(entity =>
        {
            entity.HasKey(x => x.Id);
            entity.HasIndex(x => new { x.AcademicYear, x.Name }).IsUnique();
            entity.HasIndex(x => x.IsActive);
            entity.Property(x => x.Name).HasMaxLength(120).IsRequired();
            entity.Property(x => x.AcademicYear).HasMaxLength(32).IsRequired();
            entity.Property(x => x.Type).HasConversion<string>().HasMaxLength(24).IsRequired();
            entity.Property(x => x.Notes).HasMaxLength(2000);
            entity.HasOne(x => x.LeadTeacher).WithMany().HasForeignKey(x => x.LeadTeacherId).OnDelete(DeleteBehavior.SetNull);
            entity.ToTable(table => table.HasCheckConstraint("CK_ClassGroups_Capacity_Positive", "\"Capacity\" IS NULL OR \"Capacity\" > 0"));
        });

        builder.Entity<StudentClassPlacement>(entity =>
        {
            entity.HasKey(x => x.Id);
            entity.HasIndex(x => new { x.StudentId, x.EndDate }).HasFilter("\"EndDate\" IS NULL").IsUnique();
            entity.HasIndex(x => new { x.ClassGroupId, x.EndDate });
            entity.Property(x => x.Notes).HasMaxLength(1000);
            entity.HasOne(x => x.Student).WithMany(x => x.ClassPlacements).HasForeignKey(x => x.StudentId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(x => x.ClassGroup).WithMany(x => x.StudentPlacements).HasForeignKey(x => x.ClassGroupId).OnDelete(DeleteBehavior.Restrict);
            entity.ToTable(table => table.HasCheckConstraint("CK_StudentClassPlacements_DateRange", "\"EndDate\" IS NULL OR \"EndDate\" >= \"StartDate\""));
        });

        builder.Entity<AdmissionApplication>(entity =>
        {
            entity.Property(x => x.CurrentStep).HasDefaultValue(1);
            entity.Property(x => x.CompletedStep).HasDefaultValue(0);
            entity.HasKey(x => x.Id);
            entity.HasIndex(x => x.ApplicationNumber).IsUnique();
            entity.HasIndex(x => x.Status);
            entity.Property(x => x.ApplicationNumber).HasMaxLength(32).IsRequired();
            entity.Property(x => x.AcademicYear).HasMaxLength(32);
            entity.Property(x => x.Status).HasConversion<string>().HasMaxLength(24);
            entity.Property(x => x.RequestedFeeCategory).HasConversion<string>().HasMaxLength(24);
            entity.Property(x => x.ApprovedFeeCategory).HasConversion<string>().HasMaxLength(24);
            entity.Property(x => x.Severity).HasConversion<string>().HasMaxLength(24);
            entity.Property(x => x.PhotoVideoConsent).HasConversion<string>().HasMaxLength(32);
            entity.Property(x => x.PreferredCommunicationMode).HasConversion<string>().HasMaxLength(24);
            entity.HasOne(x => x.Student).WithOne(x => x.AdmissionApplication).HasForeignKey<AdmissionApplication>(x => x.StudentId).OnDelete(DeleteBehavior.Restrict);
            entity.HasIndex(x => x.StudentId).IsUnique();
            foreach (var name in new[] { nameof(AdmissionApplication.ChildFullName), nameof(AdmissionApplication.FatherName), nameof(AdmissionApplication.MotherName), nameof(AdmissionApplication.GuardianName) })
                entity.Property<string>(name).HasMaxLength(160);
        });

        builder.Entity<OfficialMeeting>(entity =>
        {
            entity.HasKey(x => x.Id);
            entity.HasIndex(x => x.MeetingNumber).IsUnique();
            entity.HasIndex(x => x.MeetingDate);
            entity.Property(x => x.MeetingNumber).HasMaxLength(40).IsRequired();
            entity.Property(x => x.Title).HasMaxLength(200).IsRequired();
            entity.Property(x => x.Location).HasMaxLength(160);
            entity.Property(x => x.Agenda).HasMaxLength(6000).IsRequired();
            entity.Property(x => x.Summary).HasMaxLength(10000).IsRequired();
            entity.HasMany(x => x.Attendees).WithOne(x => x.OfficialMeeting)
                .HasForeignKey(x => x.OfficialMeetingId).OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<MeetingAttendee>(entity =>
        {
            entity.HasKey(x => x.Id);
            entity.HasIndex(x => new { x.OfficialMeetingId, x.DisplayOrder });
            entity.Property(x => x.FullName).HasMaxLength(160).IsRequired();
            entity.Property(x => x.PhoneNumber).HasMaxLength(40).IsRequired();
            entity.Property(x => x.Department).HasMaxLength(120).IsRequired();
            entity.Property(x => x.JobTitle).HasMaxLength(120).IsRequired();
            entity.Property(x => x.Organization).HasMaxLength(160);
        });


        builder.Entity<StudentFeeEntry>(entity =>
        {
            entity.HasKey(x => x.Id);
            entity.HasIndex(x => new { x.StudentId, x.EntryDate });
            entity.HasIndex(x => x.ReceiptNumber).IsUnique();
            entity.Property(x => x.EntryType).HasConversion<string>().HasMaxLength(16).IsRequired();
            entity.Property(x => x.Amount).HasPrecision(12, 2).IsRequired();
            entity.Property(x => x.Description).HasMaxLength(300).IsRequired();
            entity.Property(x => x.PaymentMethod).HasConversion<string>().HasMaxLength(24);
            entity.Property(x => x.ReceiptNumber).HasMaxLength(40);
            entity.Property(x => x.ReferenceNumber).HasMaxLength(100);
            entity.ToTable(table => table.HasCheckConstraint("CK_StudentFeeEntries_Amount_Positive", "\"Amount\" > 0"));
        });
        builder.Entity<StudentProgressEntry>(entity =>
        {
            entity.HasKey(x => x.Id);
            entity.HasIndex(x => new { x.StudentId, x.RecordedOn });
            entity.Property(x => x.Domain).HasConversion<string>().HasMaxLength(40).IsRequired();
            entity.Property(x => x.Outcome).HasConversion<string>().HasMaxLength(32).IsRequired();
            entity.Property(x => x.Goal).HasMaxLength(300).IsRequired();
            entity.Property(x => x.Observation).HasMaxLength(4000).IsRequired();
            entity.Property(x => x.SupportsTried).HasMaxLength(2000);
            entity.Property(x => x.NextSteps).HasMaxLength(2000);
            entity.HasOne(x => x.Student).WithMany(x => x.ProgressEntries).HasForeignKey(x => x.StudentId).OnDelete(DeleteBehavior.Restrict);
        });
        builder.Entity<StaffMember>(entity =>
        {
            entity.HasKey(x => x.Id);
            entity.HasIndex(x => x.StaffNumber).IsUnique();
            entity.HasIndex(x => x.Status);
            entity.Property(x => x.StaffNumber).HasMaxLength(32).IsRequired();
            entity.Property(x => x.FullName).HasMaxLength(160).IsRequired();
            entity.Property(x => x.PreferredName).HasMaxLength(100);
            entity.Property(x => x.Role).HasConversion<string>().HasMaxLength(32).IsRequired();
            entity.Property(x => x.JobTitle).HasMaxLength(120);
            entity.Property(x => x.PhoneNumber).HasMaxLength(40);
            entity.Property(x => x.EmailAddress).HasMaxLength(254);
            entity.Property(x => x.Status).HasConversion<string>().HasMaxLength(16).IsRequired();
            entity.Property(x => x.PayBasis).HasConversion<string>().HasMaxLength(16);
            entity.Property(x => x.AgreedPayRate).HasPrecision(12, 2);
            entity.Property(x => x.Notes).HasMaxLength(2000);
            entity.HasMany(x => x.WagePayments).WithOne(x => x.StaffMember).HasForeignKey(x => x.StaffMemberId).OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<WagePayment>(entity =>
        {
            entity.HasKey(x => x.Id);
            entity.HasIndex(x => new { x.StaffMemberId, x.PaidOn });
            entity.HasIndex(x => x.VoucherNumber).IsUnique();
            entity.Property(x => x.Amount).HasPrecision(12, 2).IsRequired();
            entity.Property(x => x.Method).HasConversion<string>().HasMaxLength(24).IsRequired();
            entity.Property(x => x.VoucherNumber).HasMaxLength(40).IsRequired();
            entity.Property(x => x.ReferenceNumber).HasMaxLength(100);
            entity.Property(x => x.Description).HasMaxLength(300);
            entity.ToTable(table => table.HasCheckConstraint("CK_WagePayments_Amount_Positive", "\"Amount\" > 0"));
        });
        builder.Entity<MaintenanceWorkOrder>(entity =>
        {
            entity.HasKey(x => x.Id);
            entity.HasIndex(x => x.WorkOrderNumber).IsUnique();
            entity.HasIndex(x => x.Status);
            entity.Property(x => x.WorkOrderNumber).HasMaxLength(40).IsRequired();
            entity.Property(x => x.Title).HasMaxLength(180).IsRequired();
            entity.Property(x => x.Category).HasConversion<string>().HasMaxLength(24).IsRequired();
            entity.Property(x => x.Description).HasMaxLength(3000).IsRequired();
            entity.Property(x => x.Location).HasMaxLength(160);
            entity.Property(x => x.Priority).HasConversion<string>().HasMaxLength(16).IsRequired();
            entity.Property(x => x.Status).HasConversion<string>().HasMaxLength(20).IsRequired();
            entity.Property(x => x.AssignedTo).HasMaxLength(160);
            entity.Property(x => x.Notes).HasMaxLength(2000);
        });

        builder.Entity<ExpenseEntry>(entity =>
        {
            entity.HasKey(x => x.Id);
            entity.HasIndex(x => x.ExpenseNumber).IsUnique();
            entity.HasIndex(x => new { x.ExpenseDate, x.Category });
            entity.HasIndex(x => x.MaintenanceWorkOrderId);
            entity.Property(x => x.ExpenseNumber).HasMaxLength(40).IsRequired();
            entity.Property(x => x.Category).HasConversion<string>().HasMaxLength(32).IsRequired();
            entity.Property(x => x.Payee).HasMaxLength(160).IsRequired();
            entity.Property(x => x.Description).HasMaxLength(500).IsRequired();
            entity.Property(x => x.Amount).HasPrecision(12, 2).IsRequired();
            entity.Property(x => x.PaymentMethod).HasConversion<string>().HasMaxLength(24).IsRequired();
            entity.Property(x => x.ReferenceNumber).HasMaxLength(100);
            entity.ToTable(table => table.HasCheckConstraint("CK_ExpenseEntries_Amount_Positive", "\"Amount\" > 0"));
            entity.HasOne(x => x.MaintenanceWorkOrder).WithMany(x => x.Expenses).HasForeignKey(x => x.MaintenanceWorkOrderId).OnDelete(DeleteBehavior.SetNull);
            entity.HasMany(x => x.Attachments).WithOne(x => x.ExpenseEntry).HasForeignKey(x => x.ExpenseEntryId).OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<ExpenseAttachment>(entity =>
        {
            entity.HasKey(x => x.Id);
            entity.HasIndex(x => x.ExpenseEntryId);
            entity.Property(x => x.OriginalFileName).HasMaxLength(255).IsRequired();
            entity.Property(x => x.StorageFileName).HasMaxLength(100).IsRequired();
            entity.Property(x => x.ContentType).HasMaxLength(100).IsRequired();
        });

        builder.Entity<AdmissionDocument>(entity =>
        {
            entity.HasKey(x => x.Id);
            entity.HasIndex(x => x.AdmissionApplicationId);
            entity.Property(x => x.DocumentType).HasConversion<string>().HasMaxLength(40);
            entity.Property(x => x.OriginalFileName).HasMaxLength(255).IsRequired();
            entity.Property(x => x.StorageFileName).HasMaxLength(100).IsRequired();
            entity.Property(x => x.ContentType).HasMaxLength(100).IsRequired();
            entity.HasOne(x => x.AdmissionApplication).WithMany(x => x.Documents).HasForeignKey(x => x.AdmissionApplicationId).OnDelete(DeleteBehavior.Cascade);
        });
    }
}
