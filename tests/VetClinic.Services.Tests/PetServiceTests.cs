using VetClinic.Data.Entities;
using VetClinic.Data.Enums;
using VetClinic.Services.Common;
using VetClinic.Services.Models;
using VetClinic.Services.Pets;

namespace VetClinic.Services.Tests;

public class PetServiceTests
{
    private static PetInputModel NewPet(string name = "Шаро") => new()
    {
        Name = "  " + name + "  ",
        SpeciesId = TestDb.DogSpeciesId,
        Breed = " ",
        Sex = PetSex.Male,
        WeightKg = 12.5m,
    };

    [Fact]
    public async Task CreateAsync_SavesTrimmedPetForOwner()
    {
        using var db = TestDb.Create();
        var owner = db.AddUser();
        var service = new PetService(db);

        var id = await service.CreateAsync(owner.Id, NewPet());

        var pet = await db.Pets.FindAsync(id);
        Assert.NotNull(pet);
        Assert.Equal("Шаро", pet.Name);
        Assert.Null(pet.Breed);
        Assert.Equal(owner.Id, pet.OwnerId);
    }

    [Fact]
    public async Task CreateAsync_UnknownSpecies_Throws()
    {
        using var db = TestDb.Create();
        var owner = db.AddUser();
        var input = NewPet();
        input.SpeciesId = 999;

        await Assert.ThrowsAsync<BusinessRuleException>(() => new PetService(db).CreateAsync(owner.Id, input));
    }

    [Fact]
    public async Task GetByOwnerAsync_ReturnsOnlyOwnPetsSortedByName()
    {
        using var db = TestDb.Create();
        var owner = db.AddUser();
        var other = db.AddUser();
        db.AddPet(owner.Id, "Чарли");
        db.AddPet(owner.Id, "Бела");
        db.AddPet(other.Id, "Чужд");

        var pets = await new PetService(db).GetByOwnerAsync(owner.Id);

        Assert.Equal(new[] { "Бела", "Чарли" }, pets.Select(p => p.Name));
        Assert.All(pets, p => Assert.Equal("Куче", p.SpeciesName));
    }

    [Fact]
    public async Task UpdateAsync_OtherOwnersPet_ReturnsFalseAndChangesNothing()
    {
        using var db = TestDb.Create();
        var owner = db.AddUser();
        var stranger = db.AddUser();
        var pet = db.AddPet(owner.Id, "Рекс");

        var updated = await new PetService(db).UpdateAsync(pet.Id, stranger.Id, NewPet("Хакнат"));

        Assert.False(updated);
        Assert.Equal("Рекс", (await db.Pets.FindAsync(pet.Id))!.Name);
    }

    [Fact]
    public async Task GetForEditAsync_OtherOwnersPet_ReturnsNull()
    {
        using var db = TestDb.Create();
        var owner = db.AddUser();
        var pet = db.AddPet(owner.Id);

        Assert.Null(await new PetService(db).GetForEditAsync(pet.Id, db.AddUser().Id));
        Assert.NotNull(await new PetService(db).GetForEditAsync(pet.Id, owner.Id));
    }

    [Fact]
    public async Task DeleteAsync_PetWithoutHistory_IsDeleted()
    {
        using var db = TestDb.Create();
        var owner = db.AddUser();
        var pet = db.AddPet(owner.Id);

        Assert.True(await new PetService(db).DeleteAsync(pet.Id, owner.Id));
        Assert.Empty(db.Pets);
    }

    [Fact]
    public async Task DeleteAsync_PetWithExamination_Throws()
    {
        using var db = TestDb.Create();
        var owner = db.AddUser();
        var pet = db.AddPet(owner.Id);
        var vet = db.AddVet();
        db.Examinations.Add(new Examination { PetId = pet.Id, VeterinarianId = vet.Id, Diagnosis = "Здрав", ExaminedOn = DateTime.Now });
        db.SaveChanges();

        await Assert.ThrowsAsync<BusinessRuleException>(() => new PetService(db).DeleteAsync(pet.Id, owner.Id));
    }

    [Fact]
    public async Task GetRecordAsync_ReturnsExaminationsAndVaccinations()
    {
        using var db = TestDb.Create();
        var owner = db.AddUser("Мария", "Георгиева");
        var pet = db.AddPet(owner.Id);
        var vet = db.AddVet();
        var exam = new Examination { PetId = pet.Id, VeterinarianId = vet.Id, Diagnosis = "Отит", ExaminedOn = DateTime.Now };
        exam.Prescriptions.Add(new Prescription { MedicationId = 1, Dosage = "2 пъти дневно" });
        db.Examinations.Add(exam);
        db.Vaccinations.Add(new Vaccination
        {
            PetId = pet.Id,
            VeterinarianId = vet.Id,
            VaccineId = 1,
            AdministeredOn = new DateOnly(2026, 1, 10),
            NextDueOn = new DateOnly(2027, 1, 10),
        });
        db.SaveChanges();

        var record = await new PetService(db).GetRecordAsync(pet.Id);

        Assert.NotNull(record);
        Assert.Equal("Мария Георгиева", record.OwnerName);
        var examination = Assert.Single(record.Examinations);
        Assert.Equal("Отит", examination.Diagnosis);
        Assert.Equal("Амоксицилин", Assert.Single(examination.Prescriptions).MedicationName);
        var vaccination = Assert.Single(record.Vaccinations);
        Assert.Equal("Бяс", vaccination.VaccineName);
        Assert.Equal("Иван Петров", vaccination.VeterinarianName);
    }

    [Fact]
    public async Task GetRecordAsync_UnknownPet_ReturnsNull()
    {
        using var db = TestDb.Create();

        Assert.Null(await new PetService(db).GetRecordAsync(42));
    }
}
