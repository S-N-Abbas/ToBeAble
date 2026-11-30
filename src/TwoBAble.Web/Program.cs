using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using TwoBAble.Core;
using TwoBAble.Data.Identity;
using TwoBAble.Data.Persistence;
using TwoBAble.Web.Infrastructure;

var builder = WebApplication.CreateBuilder(args);

var connectionString = builder.Configuration.GetConnectionString("SchoolDatabase")
    ?? throw new InvalidOperationException("Connection string 'SchoolDatabase' is not configured.");

builder.Services.AddDbContext<SchoolDbContext>(options => options.UseNpgsql(connectionString));
builder.Services.AddMemoryCache();
builder.Services.AddScoped<SchoolSettingsProvider>();
builder.Services
    .AddDefaultIdentity<ApplicationUser>(options =>
    {
        options.SignIn.RequireConfirmedAccount = false;
        options.User.RequireUniqueEmail = true;
        options.Password.RequiredLength = 12;
        options.Password.RequireDigit = true;
        options.Password.RequireLowercase = true;
        options.Password.RequireUppercase = true;
        options.Password.RequireNonAlphanumeric = true;
        options.Lockout.MaxFailedAccessAttempts = 5;
        options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(10);
    })
    .AddRoles<IdentityRole>()
    .AddEntityFrameworkStores<SchoolDbContext>();

builder.Services.ConfigureApplicationCookie(options => options.AccessDeniedPath = "/Identity/Account/AccessDenied");

builder.Services.AddAuthorization(options =>
{
    options.AddPolicy("AdminOnly", policy => policy.RequireRole(SchoolRoles.Admin));
    options.AddPolicy("OfficeStaff", policy => policy.RequireRole(SchoolRoles.Admin, SchoolRoles.Clerk));
});

builder.Services.AddRazorPages();

var app = builder.Build();

if (args is ["--setup-admin"])
{
    await InitialAdminSetup.RunAsync(app.Services);
    return;
}

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error");
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}

app.UseHttpsRedirection();

app.UseRouting();

app.UseAuthentication();
app.UseAuthorization();

app.MapStaticAssets();
app.MapRazorPages()
   .WithStaticAssets();

app.Run();


