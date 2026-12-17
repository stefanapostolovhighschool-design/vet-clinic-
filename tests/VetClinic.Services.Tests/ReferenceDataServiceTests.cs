using VetClinic.Services.Common;
using VetClinic.Services.Models;
using VetClinic.Services.ReferenceData;

namespace VetClinic.Services.Tests;

public class ReferenceDataServiceTests
{
    [Fact]
    public async Task GetOverviewAsync_ReturnsSeededDataWithUsage()
    {
        using var db = TestDb.Create();
        db.AddPet(db.AddUser().Id);

        var overview = await new ReferenceDataService(db).GetOverviewAsync();

        Assert.Equal(6, overview.Species.Count);
        Assert.Equal(5, overview.Vaccines.Count);
        Assert.Equal(5, overview.Medications.Count);
        Assert.Equal(1, overview.Species.Single(s => s.Name == "Куче").UsageCount);
        Assert.Equal("12 мес.", overview.Vaccines.Single(v => v.Name == "Бяс").Details);
    }

    [Fact]
    public async Task AddSpeciesAsync_NewName_IsSaved()
    {
        using var db = TestDb.Create();

        await new ReferenceDataService(db).AddSpeciesAsync(new SpeciesInputModel { Name = "  Заек " });

        Assert.Contains(db.Species, s => s.Name == "Заек");
    }

    [Fact]
    public async Task AddSpeciesAsync_DuplicateNameIgnoringCase_Throws()
    {
        using var db = TestDb.Create();

        await Assert.ThrowsAsync<BusinessRuleException>(
            () => new ReferenceDataService(db).AddSpeciesAsync(new SpeciesInputModel { Name = "куче" }));
    }

    [Fact]
    public async Task AddVaccineAndMedication_AreSaved()
    {
        using var db = TestDb.Create();
        var service = new ReferenceDataService(db);

        await service.AddVaccineAsync(new VaccineInputModel { Name = "Пироплазмоза", ValidityMonths = 6 });
        await service.AddMedicationAsync(new MedicationInputModel { Name = "Дексаметазон", Description = " " });

        Assert.Equal(6, db.Vaccines.Single(v => v.Name == "Пироплазмоза").ValidityMonths);
        Assert.Null(db.Medications.Single(m => m.Name == "Дексаметазон").Description);
    }

    [Fact]
    public async Task DeleteSpeciesAsync_InUse_Throws()
    {
        using var db = TestDb.Create();
        db.AddPet(db.AddUser().Id);

        await Assert.ThrowsAsync<BusinessRuleException>(() => new ReferenceDataService(db).DeleteSpeciesAsync(TestDb.DogSpeciesId));
    }

    [Fact]
    public async Task Delete_UnusedItems_AreRemoved()
    {
        using var db = TestDb.Create();
        var service = new ReferenceDataService(db);

        Assert.True(await service.DeleteSpeciesAsync(6));
        Assert.True(await service.DeleteVaccineAsync(5));
        Assert.True(await service.DeleteMedicationAsync(5));
        Assert.False(await service.DeleteSpeciesAsync(6));
        Assert.Equal(5, db.Species.Count());
    }

    [Fact]
    public async Task Options_AreSortedByName()
    {
        using var db = TestDb.Create();

        var species = await new ReferenceDataService(db).GetSpeciesOptionsAsync();

        Assert.Equal(species.Select(s => s.Name).OrderBy(n => n), species.Select(s => s.Name));
    }
}
