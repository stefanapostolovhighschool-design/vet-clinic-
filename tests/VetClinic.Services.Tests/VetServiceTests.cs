using VetClinic.Data.Entities;
using VetClinic.Services.Vets;

namespace VetClinic.Services.Tests;

public class VetServiceTests
{
    [Fact]
    public async Task GetAllAsync_ReturnsVetsWithScheduleFromMonday()
    {
        using var db = TestDb.Create();
        var vet = db.AddVet("Иван", "Петров");
        db.WorkSchedules.Add(new WorkSchedule { VeterinarianId = vet.Id, DayOfWeek = DayOfWeek.Sunday, StartTime = new TimeOnly(10, 0), EndTime = new TimeOnly(12, 0) });
        db.SaveChanges();

        var vets = await new VetService(db).GetAllAsync();

        var item = Assert.Single(vets);
        Assert.Equal("Иван Петров", item.FullName);
        Assert.Equal(DayOfWeek.Monday, item.Schedule.First().DayOfWeek);
        Assert.Equal(DayOfWeek.Sunday, item.Schedule.Last().DayOfWeek);
        Assert.Equal(6, item.Schedule.Count);
    }

    [Fact]
    public async Task GetIdByUserIdAsync_ReturnsVetIdOrNull()
    {
        using var db = TestDb.Create();
        var vet = db.AddVet();
        var owner = db.AddUser();
        var service = new VetService(db);

        Assert.Equal(vet.Id, await service.GetIdByUserIdAsync(vet.UserId));
        Assert.Null(await service.GetIdByUserIdAsync(owner.Id));
    }

    [Fact]
    public async Task GetOptionsAsync_PrefixesDoctorTitle()
    {
        using var db = TestDb.Create();
        db.AddVet("Иван", "Петров");

        var option = Assert.Single(await new VetService(db).GetOptionsAsync());

        Assert.Equal("д-р Иван Петров", option.Name);
    }
}
