using Microsoft.AspNetCore.Identity;

namespace TicketBooking.Api.Features.Auth
{
    public static class RoleSeeder
    {
        public static async Task SeedAsync(
            RoleManager<IdentityRole<int>> roleManager)
        {
            string[] roles =
            [
                AppRoles.Admin,
                AppRoles.Customer
            ];

            foreach (var role in roles)
            {
                if (await roleManager.RoleExistsAsync(role))
                    continue;

                var result = await roleManager.CreateAsync(
                    new IdentityRole<int>(role));

                if (!result.Succeeded)
                    throw new InvalidOperationException(
                        $"Failed to create role: {role}");
            }
        }
    }
}
