using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using TwoBAble.Core;
using TwoBAble.Data.Identity;
using TwoBAble.Data.Persistence;

var builder = WebApplication.CreateBuilder(args);

var connectionString = builder.Configuration.GetConnectionString("SchoolDatabase")
    ?? throw new InvalidOperationException("Connection string 'SchoolDatabase' is not configured.");

builder.Services.AddDbContext<SchoolDbContext>(options => options.UseNpgsql(connectionString));
builder.Services
    .AddDefaultIdentity<ApplicationUser>(options =>
    {
        options.SignIn.RequireConfirmedAccount = false;
        options.User.RequireUniqueEmail = false;
    })
    .AddRoles<IdentityRole>()
    .AddEntityFrameworkStores<SchoolDbContext>();

builder.Services.AddAuthorization(options =>
{
    options.AddPolicy("AdminOnly", policy => policy.RequireRole(SchoolRoles.Admin));
    options.AddPolicy("OfficeStaff", policy => policy.RequireRole(SchoolRoles.Admin, SchoolRoles.Clerk));
});

builder.Services.AddRazorPages();

var app = builder.Build();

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
