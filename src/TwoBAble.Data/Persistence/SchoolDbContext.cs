using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using TwoBAble.Core.Students;
using TwoBAble.Data.Identity;

namespace TwoBAble.Data.Persistence;

/// <summary>
/// Shared PostgreSQL database context for school records and user accounts.
/// Student and identity records share the school's central database.
/// </summary>
public sealed class SchoolDbContext(DbContextOptions<SchoolDbContext> options)
    : IdentityDbContext<ApplicationUser>(options)
{
    public DbSet<Student> Students => Set<Student>();

    public DbSet<StudentContact> StudentContacts => Set<StudentContact>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        builder.Entity<Student>(entity =>
        {
            entity.HasKey(student => student.Id);
            entity.HasIndex(student => student.StudentNumber).IsUnique();
            entity.Property(student => student.StudentNumber).HasMaxLength(32).IsRequired();
            entity.Property(student => student.FullName).HasMaxLength(160).IsRequired();
            entity.Property(student => student.PreferredName).HasMaxLength(100);
            entity.Property(student => student.Status).HasConversion<string>().HasMaxLength(24);
            entity.HasMany(student => student.Contacts)
                .WithOne(contact => contact.Student)
                .HasForeignKey(contact => contact.StudentId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<StudentContact>(entity =>
        {
            entity.HasKey(contact => contact.Id);
            entity.HasIndex(contact => contact.StudentId);
            entity.Property(contact => contact.FullName).HasMaxLength(160).IsRequired();
            entity.Property(contact => contact.Relationship).HasMaxLength(80).IsRequired();
            entity.Property(contact => contact.PhoneNumber).HasMaxLength(40).IsRequired();
            entity.Property(contact => contact.EmailAddress).HasMaxLength(254);
        });
    }
}
