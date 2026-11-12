using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using TwoBAble.Data.Identity;

namespace TwoBAble.Data.Persistence;

/// <summary>
/// Shared PostgreSQL database context for school records and user accounts.
/// Domain tables will be added as their workflows are implemented.
/// </summary>
public sealed class SchoolDbContext(DbContextOptions<SchoolDbContext> options)
    : IdentityDbContext<ApplicationUser>(options)
{
}
