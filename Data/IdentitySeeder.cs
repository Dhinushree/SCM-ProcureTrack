
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Configuration;

namespace DotNetAssignmentApp.Data
{
    public static class IdentitySeeder
    {
        public static async Task SeedRolesAndUsersAsync(
            IServiceProvider serviceProvider)
        {
            var roleManager = serviceProvider
                .GetRequiredService<RoleManager<IdentityRole>>();

            var userManager = serviceProvider
                .GetRequiredService<UserManager<IdentityUser>>();

            var configuration = serviceProvider
                .GetRequiredService<IConfiguration>();

            // Read passwords from User Secrets
            var procurementPassword =
                configuration["DemoUsers:ProcurementPassword"];

            var warehousePassword =
                configuration["DemoUsers:WarehousePassword"];

            if (string.IsNullOrWhiteSpace(procurementPassword) ||
                string.IsNullOrWhiteSpace(warehousePassword))
            {
                throw new InvalidOperationException(
                    "Demo user passwords are missing from configuration.");
            }

            // Create the two required roles
            string[] roles =
            {
                "Procurement Officer",
                "Warehouse Storekeeper"
            };

            foreach (var role in roles)
            {
                if (!await roleManager.RoleExistsAsync(role))
                {
                    await roleManager.CreateAsync(
                        new IdentityRole(role));
                }
            }

            // Demo users for testing role-based access
            await CreateUserAsync(
                userManager,
                "procurement@scm.local",
                procurementPassword,
                "Procurement Officer");

            await CreateUserAsync(
                userManager,
                "warehouse@scm.local",
                warehousePassword,
                "Warehouse Storekeeper");
        }

        private static async Task CreateUserAsync(
            UserManager<IdentityUser> userManager,
            string email,
            string password,
            string role)
        {
            var user = await userManager.FindByEmailAsync(email);

            if (user == null)
            {
                user = new IdentityUser
                {
                    UserName = email,
                    Email = email,
                    EmailConfirmed = true
                };

                var result = await userManager.CreateAsync(
                    user, password);

                if (!result.Succeeded)
                {
                    throw new Exception(
                        string.Join(", ",
                            result.Errors.Select(e => e.Description)));
                }
            }

            if (!await userManager.IsInRoleAsync(user, role))
            {
                await userManager.AddToRoleAsync(user, role);
            }
        }
    }
}
