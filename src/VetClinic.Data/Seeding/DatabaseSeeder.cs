using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using VetClinic.Data.Entities;
using VetClinic.Data.Enums;

namespace VetClinic.Data.Seeding;

/// <summary>
/// Creates the roles and the demo accounts. Safe to run on every start: existing data is left untouched.
/// </summary>
public static class DatabaseSeeder
{
    public const string AdminEmail = "admin@vetclinic.local";
    public const string VetEmail = "vet@vetclinic.local";
    public const string OwnerEmail = "owner@vetclinic.local";
    public const string DemoPasswordKey = "Seed:DemoPassword";

    public static async Task SeedAsync(IServiceProvider services, IConfiguration configuration)
    {
        var logger = services.GetRequiredService<ILoggerFactory>().CreateLogger(typeof(DatabaseSeeder));
        var roleManager = services.GetRequiredService<RoleManager<IdentityRole>>();
        var userManager = services.GetRequiredService<UserManager<ApplicationUser>>();
        var db = services.GetRequiredService<VetClinicDbContext>();

        foreach (var role in Roles.All)
        {
            if (!await roleManager.RoleExistsAsync(role))
            {
                EnsureSucceeded(await roleManager.CreateAsync(new IdentityRole(role)), $"role {role}");
            }
        }

        var password = configuration[DemoPasswordKey];
        if (string.IsNullOrWhiteSpace(password))
        {
            logger.LogWarning("'{Key}' is not set, demo accounts were not created.", DemoPasswordKey);
            return;
        }

        await EnsureUserAsync(userManager, AdminEmail, "Администратор", "Демо", "0888000001", password, Roles.Admin);

        var vetUser = await EnsureUserAsync(userManager, VetEmail, "Иван", "Петров", "0888000002", password, Roles.Vet);
        if (!await db.Veterinarians.AnyAsync(v => v.UserId == vetUser.Id))
        {
            var vet = new Veterinarian
            {
                UserId = vetUser.Id,
                Specialization = "Дребни животни",
                Bio = "Демо профил на ветеринарен лекар.",
            };

            for (var day = DayOfWeek.Monday; day <= DayOfWeek.Friday; day++)
            {
                vet.WorkSchedules.Add(new WorkSchedule
                {
                    DayOfWeek = day,
                    StartTime = new TimeOnly(9, 0),
                    EndTime = new TimeOnly(17, 0),
                });
            }

            db.Veterinarians.Add(vet);
        }

        var ownerUser = await EnsureUserAsync(userManager, OwnerEmail, "Мария", "Георгиева", "0888000003", password, Roles.Owner);
        if (!await db.Pets.AnyAsync(p => p.OwnerId == ownerUser.Id))
        {
            db.Pets.Add(new Pet
            {
                Name = "Рекс",
                SpeciesId = 1,
                Breed = "Лабрадор",
                Sex = PetSex.Male,
                DateOfBirth = new DateOnly(2021, 4, 10),
                WeightKg = 28.5m,
                OwnerId = ownerUser.Id,
            });
        }

        await db.SaveChangesAsync();
    }

    private static async Task<ApplicationUser> EnsureUserAsync(
        UserManager<ApplicationUser> userManager,
        string email,
        string firstName,
        string lastName,
        string phone,
        string password,
        string role)
    {
        var user = await userManager.FindByEmailAsync(email);
        if (user is null)
        {
            user = new ApplicationUser
            {
                UserName = email,
                Email = email,
                EmailConfirmed = true,
                FirstName = firstName,
                LastName = lastName,
                PhoneNumber = phone,
            };
            EnsureSucceeded(await userManager.CreateAsync(user, password), email);
        }

        if (!await userManager.IsInRoleAsync(user, role))
        {
            EnsureSucceeded(await userManager.AddToRoleAsync(user, role), $"{email} -> {role}");
        }

        return user;
    }

    private static void EnsureSucceeded(IdentityResult result, string what)
    {
        if (!result.Succeeded)
        {
            var errors = string.Join("; ", result.Errors.Select(e => e.Description));
            throw new InvalidOperationException($"Seeding failed for {what}: {errors}");
        }
    }
}
