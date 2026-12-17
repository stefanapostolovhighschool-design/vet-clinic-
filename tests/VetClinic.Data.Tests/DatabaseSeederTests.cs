using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using VetClinic.Data.Entities;
using VetClinic.Data.Seeding;

namespace VetClinic.Data.Tests;

public class DatabaseSeederTests
{
    private const string DemoPassword = "Demo1234!";

    private static ServiceProvider BuildServices()
    {
        var databaseName = Guid.NewGuid().ToString();
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddDbContext<VetClinicDbContext>(options => options.UseInMemoryDatabase(databaseName));
        services.AddIdentityCore<ApplicationUser>()
            .AddRoles<IdentityRole>()
            .AddEntityFrameworkStores<VetClinicDbContext>();

        var provider = services.BuildServiceProvider();
        using var scope = provider.CreateScope();
        scope.ServiceProvider.GetRequiredService<VetClinicDbContext>().Database.EnsureCreated();
        return provider;
    }

    private static IConfiguration BuildConfig(string? password) =>
        new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?> { ["Seed:DemoPassword"] = password })
            .Build();

    private static async Task SeedAsync(ServiceProvider provider, string? password = DemoPassword)
    {
        using var scope = provider.CreateScope();
        await DatabaseSeeder.SeedAsync(scope.ServiceProvider, BuildConfig(password));
    }

    [Fact]
    public async Task SeedAsync_CreatesThreeRoles()
    {
        using var provider = BuildServices();

        await SeedAsync(provider);

        using var scope = provider.CreateScope();
        var roleNames = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>()
            .Roles.Select(r => r.Name).ToList();
        Assert.Equal(Roles.All.OrderBy(r => r), roleNames.OrderBy(r => r));
    }

    [Theory]
    [InlineData(DatabaseSeeder.AdminEmail, Roles.Admin)]
    [InlineData(DatabaseSeeder.VetEmail, Roles.Vet)]
    [InlineData(DatabaseSeeder.OwnerEmail, Roles.Owner)]
    public async Task SeedAsync_CreatesDemoUserInItsRole(string email, string role)
    {
        using var provider = BuildServices();

        await SeedAsync(provider);

        using var scope = provider.CreateScope();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var user = await userManager.FindByEmailAsync(email);
        Assert.NotNull(user);
        Assert.True(await userManager.IsInRoleAsync(user, role));
        Assert.True(await userManager.CheckPasswordAsync(user, DemoPassword));
    }

    [Fact]
    public async Task SeedAsync_CreatesVetProfileWithWeekdaySchedule()
    {
        using var provider = BuildServices();

        await SeedAsync(provider);

        using var scope = provider.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<VetClinicDbContext>();
        var vet = await db.Veterinarians.Include(v => v.User).Include(v => v.WorkSchedules).SingleAsync();
        Assert.Equal(DatabaseSeeder.VetEmail, vet.User.Email);
        Assert.Equal(
            new[] { DayOfWeek.Monday, DayOfWeek.Tuesday, DayOfWeek.Wednesday, DayOfWeek.Thursday, DayOfWeek.Friday },
            vet.WorkSchedules.Select(w => w.DayOfWeek).OrderBy(d => d));
        Assert.All(vet.WorkSchedules, w =>
        {
            Assert.Equal(new TimeOnly(9, 0), w.StartTime);
            Assert.Equal(new TimeOnly(17, 0), w.EndTime);
        });
    }

    [Fact]
    public async Task SeedAsync_CreatesDemoPetForOwner()
    {
        using var provider = BuildServices();

        await SeedAsync(provider);

        using var scope = provider.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<VetClinicDbContext>();
        var pet = await db.Pets.Include(p => p.Owner).SingleAsync();
        Assert.Equal(DatabaseSeeder.OwnerEmail, pet.Owner.Email);
    }

    [Fact]
    public async Task SeedAsync_RunTwice_DoesNotDuplicate()
    {
        using var provider = BuildServices();

        await SeedAsync(provider);
        await SeedAsync(provider);

        using var scope = provider.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<VetClinicDbContext>();
        Assert.Equal(3, await db.Roles.CountAsync());
        Assert.Equal(3, await db.Users.CountAsync());
        Assert.Equal(1, await db.Veterinarians.CountAsync());
        Assert.Equal(5, await db.WorkSchedules.CountAsync());
        Assert.Equal(1, await db.Pets.CountAsync());
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    public async Task SeedAsync_WithoutDemoPassword_CreatesRolesOnly(string? password)
    {
        using var provider = BuildServices();

        await SeedAsync(provider, password);

        using var scope = provider.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<VetClinicDbContext>();
        Assert.Equal(3, await db.Roles.CountAsync());
        Assert.Equal(0, await db.Users.CountAsync());
    }

    [Fact]
    public async Task ReferenceData_IsSeeded()
    {
        using var provider = BuildServices();

        using var scope = provider.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<VetClinicDbContext>();
        Assert.Equal(6, await db.Species.CountAsync());
        Assert.Equal(5, await db.Vaccines.CountAsync());
        Assert.Equal(5, await db.Medications.CountAsync());
        Assert.True(await db.Vaccines.AllAsync(v => v.ValidityMonths >= 1 && v.ValidityMonths <= 60));
    }
}
