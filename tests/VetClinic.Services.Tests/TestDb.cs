using Microsoft.EntityFrameworkCore;
using VetClinic.Data;
using VetClinic.Data.Entities;

namespace VetClinic.Services.Tests;

/// <summary>Fresh in-memory database with the reference data (species, vaccines, medications).</summary>
internal static class TestDb
{
    public const int DogSpeciesId = 1;

    public static VetClinicDbContext Create()
    {
        var options = new DbContextOptionsBuilder<VetClinicDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        var db = new VetClinicDbContext(options);
        db.Database.EnsureCreated();
        return db;
    }

    public static ApplicationUser AddUser(this VetClinicDbContext db, string firstName = "Мария", string lastName = "Иванова")
    {
        var user = new ApplicationUser
        {
            Id = Guid.NewGuid().ToString(),
            UserName = $"{Guid.NewGuid():N}@test.local",
            FirstName = firstName,
            LastName = lastName,
        };
        db.Users.Add(user);
        db.SaveChanges();
        return user;
    }

    public static Pet AddPet(this VetClinicDbContext db, string ownerId, string name = "Рекс")
    {
        var pet = new Pet { Name = name, OwnerId = ownerId, SpeciesId = DogSpeciesId };
        db.Pets.Add(pet);
        db.SaveChanges();
        return pet;
    }

    /// <summary>Vet working Monday to Friday, 09:00–17:00.</summary>
    public static Veterinarian AddVet(this VetClinicDbContext db, string firstName = "Иван", string lastName = "Петров")
    {
        var user = db.AddUser(firstName, lastName);
        var vet = new Veterinarian { UserId = user.Id, Specialization = "Дребни животни" };
        for (var day = DayOfWeek.Monday; day <= DayOfWeek.Friday; day++)
        {
            vet.WorkSchedules.Add(new WorkSchedule { DayOfWeek = day, StartTime = new TimeOnly(9, 0), EndTime = new TimeOnly(17, 0) });
        }

        db.Veterinarians.Add(vet);
        db.SaveChanges();
        return vet;
    }
}
