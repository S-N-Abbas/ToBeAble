using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using TwoBAble.Core;
using TwoBAble.Data.Identity;

namespace TwoBAble.Web.Infrastructure;

internal static class InitialAdminSetup
{
    public static async Task RunAsync(IServiceProvider services)
    {
        await using var scope = services.CreateAsyncScope();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();

        if (await userManager.Users.AnyAsync())
        {
            Console.Error.WriteLine("Admin setup is only available while the user store is empty.");
            return;
        }

        Console.Write("Initial Admin email: ");
        var email = Console.ReadLine()?.Trim();
        if (string.IsNullOrWhiteSpace(email))
        {
            Console.Error.WriteLine("An email address is required.");
            return;
        }

        Console.Write("Create a password (input hidden): ");
        var password = ReadHiddenPassword();
        Console.WriteLine();
        Console.Write("Confirm password (input hidden): ");
        var confirmation = ReadHiddenPassword();
        Console.WriteLine();

        if (!string.Equals(password, confirmation, StringComparison.Ordinal))
        {
            Console.Error.WriteLine("The passwords did not match. No account was created.");
            return;
        }

        if (!await roleManager.RoleExistsAsync(SchoolRoles.Admin))
        {
            var roleResult = await roleManager.CreateAsync(new IdentityRole(SchoolRoles.Admin));
            if (!roleResult.Succeeded)
            {
                WriteErrors("Could not create the Admin role", roleResult.Errors);
                return;
            }
        }

        var admin = new ApplicationUser
        {
            UserName = email,
            Email = email
        };

        var createResult = await userManager.CreateAsync(admin, password);
        if (!createResult.Succeeded)
        {
            WriteErrors("Could not create the Admin account", createResult.Errors);
            return;
        }

        var assignmentResult = await userManager.AddToRoleAsync(admin, SchoolRoles.Admin);
        if (!assignmentResult.Succeeded)
        {
            await userManager.DeleteAsync(admin);
            WriteErrors("Could not assign the Admin role; the new account was removed", assignmentResult.Errors);
            return;
        }

        Console.WriteLine($"Initial Admin account '{email}' was created. Store its credentials securely.");
    }

    private static string ReadHiddenPassword()
    {
        var password = new System.Text.StringBuilder();
        while (true)
        {
            var key = Console.ReadKey(intercept: true);
            if (key.Key == ConsoleKey.Enter)
            {
                break;
            }

            if (key.Key == ConsoleKey.Backspace)
            {
                if (password.Length > 0)
                {
                    password.Length--;
                    Console.Write("\b \b");
                }

                continue;
            }

            if (!char.IsControl(key.KeyChar))
            {
                password.Append(key.KeyChar);
                Console.Write('*');
            }
        }

        return password.ToString();
    }

    private static void WriteErrors(string heading, IEnumerable<IdentityError> errors)
    {
        Console.Error.WriteLine(heading + ":");
        foreach (var error in errors)
        {
            Console.Error.WriteLine($"- {error.Description}");
        }
    }
}
