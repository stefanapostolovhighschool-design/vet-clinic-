using VetClinic.Data;
using VetClinic.Data.Entities;
using VetClinic.Data.Enums;
using VetClinic.Services.Appointments;
using VetClinic.Services.Common;
using VetClinic.Services.Models;

namespace VetClinic.Services.Tests;

public class AppointmentServiceTests
{
    // Monday 14 Dec 2026, 10:10. The test vet works Monday–Friday 09:00–17:00.
    private static readonly DateTime Now = new(2026, 12, 14, 10, 10, 0);
    private static readonly DateOnly Tuesday = new(2026, 12, 15);
    private static readonly DateOnly Saturday = new(2026, 12, 19);

    private static AppointmentService CreateService(VetClinicDbContext db) => new(db, new FixedTimeProvider(Now));

    private static BookAppointmentInputModel Booking(Pet pet, Veterinarian vet, DateTime startsAt) => new()
    {
        PetId = pet.Id,
        VeterinarianId = vet.Id,
        StartsAt = startsAt,
        Reason = "  Ваксина  ",
    };

    [Fact]
    public async Task GetFreeSlotsAsync_WorkingDay_ReturnsHalfHourSlotsInsideSchedule()
    {
        using var db = TestDb.Create();
        var vet = db.AddVet();

        var slots = await CreateService(db).GetFreeSlotsAsync(vet.Id, Tuesday);

        Assert.Equal(16, slots.Count);
        Assert.Equal(Tuesday.ToDateTime(new TimeOnly(9, 0)), slots[0]);
        Assert.Equal(Tuesday.ToDateTime(new TimeOnly(16, 30)), slots[^1]);
    }

    [Fact]
    public async Task GetFreeSlotsAsync_DayOff_ReturnsNoSlots()
    {
        using var db = TestDb.Create();
        var vet = db.AddVet();

        Assert.Empty(await CreateService(db).GetFreeSlotsAsync(vet.Id, Saturday));
    }

    [Fact]
    public async Task GetFreeSlotsAsync_Today_SkipsPastSlots()
    {
        using var db = TestDb.Create();
        var vet = db.AddVet();

        var slots = await CreateService(db).GetFreeSlotsAsync(vet.Id, DateOnly.FromDateTime(Now));

        Assert.Equal(Now.Date.AddHours(10).AddMinutes(30), slots[0]);
    }

    [Fact]
    public async Task GetFreeSlotsAsync_ExcludesScheduledButNotCancelledAppointments()
    {
        using var db = TestDb.Create();
        var vet = db.AddVet();
        var pet = db.AddPet(db.AddUser().Id);
        var nine = Tuesday.ToDateTime(new TimeOnly(9, 0));
        var ten = Tuesday.ToDateTime(new TimeOnly(10, 0));
        db.Appointments.AddRange(
            new Appointment { PetId = pet.Id, VeterinarianId = vet.Id, StartsAt = nine, DurationMinutes = 30 },
            new Appointment { PetId = pet.Id, VeterinarianId = vet.Id, StartsAt = ten, DurationMinutes = 30, Status = AppointmentStatus.Cancelled });
        db.SaveChanges();

        var slots = await CreateService(db).GetFreeSlotsAsync(vet.Id, Tuesday);

        Assert.DoesNotContain(nine, slots);
        Assert.Contains(ten, slots);
    }

    [Fact]
    public async Task BookAsync_FreeSlot_SavesScheduledAppointment()
    {
        using var db = TestDb.Create();
        var owner = db.AddUser();
        var pet = db.AddPet(owner.Id);
        var vet = db.AddVet();
        var start = Tuesday.ToDateTime(new TimeOnly(11, 0));

        var id = await CreateService(db).BookAsync(owner.Id, Booking(pet, vet, start));

        var appointment = await db.Appointments.FindAsync(id);
        Assert.NotNull(appointment);
        Assert.Equal(AppointmentStatus.Scheduled, appointment.Status);
        Assert.Equal(start, appointment.StartsAt);
        Assert.Equal(30, appointment.DurationMinutes);
        Assert.Equal("Ваксина", appointment.Reason);
    }

    [Fact]
    public async Task BookAsync_SameSlotTwice_SecondBookingIsRejected()
    {
        using var db = TestDb.Create();
        var owner = db.AddUser();
        var vet = db.AddVet();
        var start = Tuesday.ToDateTime(new TimeOnly(11, 0));
        var service = CreateService(db);
        await service.BookAsync(owner.Id, Booking(db.AddPet(owner.Id, "Рекс"), vet, start));

        await Assert.ThrowsAsync<BusinessRuleException>(
            () => service.BookAsync(owner.Id, Booking(db.AddPet(owner.Id, "Бела"), vet, start)));
    }

    [Theory]
    [InlineData("2026-12-14T09:30:00")] // in the past
    [InlineData("2026-12-15T08:30:00")] // before working hours
    [InlineData("2026-12-15T17:00:00")] // after working hours
    [InlineData("2026-12-15T11:15:00")] // not on a slot boundary
    [InlineData("2026-12-19T11:00:00")] // day off
    public async Task BookAsync_TimeOutsideFreeSlots_Throws(string startsAt)
    {
        using var db = TestDb.Create();
        var owner = db.AddUser();
        var pet = db.AddPet(owner.Id);
        var vet = db.AddVet();

        await Assert.ThrowsAsync<BusinessRuleException>(
            () => CreateService(db).BookAsync(owner.Id, Booking(pet, vet, DateTime.Parse(startsAt))));
    }

    [Fact]
    public async Task BookAsync_SomeoneElsesPet_Throws()
    {
        using var db = TestDb.Create();
        var pet = db.AddPet(db.AddUser().Id);
        var vet = db.AddVet();
        var stranger = db.AddUser();

        await Assert.ThrowsAsync<BusinessRuleException>(
            () => CreateService(db).BookAsync(stranger.Id, Booking(pet, vet, Tuesday.ToDateTime(new TimeOnly(11, 0)))));
    }

    [Fact]
    public async Task BookAsync_PetAlreadyBookedWithAnotherVetAtSameTime_Throws()
    {
        using var db = TestDb.Create();
        var owner = db.AddUser();
        var pet = db.AddPet(owner.Id);
        var start = Tuesday.ToDateTime(new TimeOnly(11, 0));
        var service = CreateService(db);
        await service.BookAsync(owner.Id, Booking(pet, db.AddVet("Иван", "Петров"), start));

        await Assert.ThrowsAsync<BusinessRuleException>(
            () => service.BookAsync(owner.Id, Booking(pet, db.AddVet("Елена", "Колева"), start)));
    }

    [Fact]
    public async Task BookAsync_WithoutTime_Throws()
    {
        using var db = TestDb.Create();
        var owner = db.AddUser();
        var input = new BookAppointmentInputModel { PetId = db.AddPet(owner.Id).Id, VeterinarianId = db.AddVet().Id };

        await Assert.ThrowsAsync<BusinessRuleException>(() => CreateService(db).BookAsync(owner.Id, input));
    }

    [Fact]
    public async Task CancelAsync_FutureAppointment_IsCancelledAndSlotIsFreeAgain()
    {
        using var db = TestDb.Create();
        var owner = db.AddUser();
        var pet = db.AddPet(owner.Id);
        var vet = db.AddVet();
        var start = Tuesday.ToDateTime(new TimeOnly(11, 0));
        var service = CreateService(db);
        var id = await service.BookAsync(owner.Id, Booking(pet, vet, start));

        await service.CancelAsync(id, owner.Id);

        var appointment = await db.Appointments.FindAsync(id);
        Assert.Equal(AppointmentStatus.Cancelled, appointment!.Status);
        Assert.Equal(Now, appointment.CancelledOn);
        Assert.Contains(start, await service.GetFreeSlotsAsync(vet.Id, Tuesday));
    }

    [Fact]
    public async Task CancelAsync_SomeoneElsesAppointment_Throws()
    {
        using var db = TestDb.Create();
        var owner = db.AddUser();
        var service = CreateService(db);
        var id = await service.BookAsync(owner.Id, Booking(db.AddPet(owner.Id), db.AddVet(), Tuesday.ToDateTime(new TimeOnly(11, 0))));

        await Assert.ThrowsAsync<BusinessRuleException>(() => service.CancelAsync(id, db.AddUser().Id));
    }

    [Fact]
    public async Task CancelAsync_PastAppointment_Throws()
    {
        using var db = TestDb.Create();
        var owner = db.AddUser();
        var pet = db.AddPet(owner.Id);
        var appointment = new Appointment { PetId = pet.Id, VeterinarianId = db.AddVet().Id, StartsAt = Now.AddHours(-1), DurationMinutes = 30 };
        db.Appointments.Add(appointment);
        db.SaveChanges();

        await Assert.ThrowsAsync<BusinessRuleException>(() => CreateService(db).CancelAsync(appointment.Id, owner.Id));
    }

    [Fact]
    public async Task CancelAsync_AlreadyCancelled_Throws()
    {
        using var db = TestDb.Create();
        var owner = db.AddUser();
        var service = CreateService(db);
        var id = await service.BookAsync(owner.Id, Booking(db.AddPet(owner.Id), db.AddVet(), Tuesday.ToDateTime(new TimeOnly(11, 0))));
        await service.CancelAsync(id, owner.Id);

        await Assert.ThrowsAsync<BusinessRuleException>(() => service.CancelAsync(id, owner.Id));
    }

    [Fact]
    public async Task GetForOwnerAsync_ReturnsOwnAppointmentsNewestFirst()
    {
        using var db = TestDb.Create();
        var owner = db.AddUser();
        var pet = db.AddPet(owner.Id);
        var vet = db.AddVet("Иван", "Петров");
        var service = CreateService(db);
        await service.BookAsync(owner.Id, Booking(pet, vet, Tuesday.ToDateTime(new TimeOnly(9, 0))));
        await service.BookAsync(owner.Id, Booking(pet, vet, Tuesday.ToDateTime(new TimeOnly(15, 0))));
        var other = db.AddUser();
        await service.BookAsync(other.Id, Booking(db.AddPet(other.Id), vet, Tuesday.ToDateTime(new TimeOnly(12, 0))));

        var list = await service.GetForOwnerAsync(owner.Id);

        Assert.Equal(2, list.Count);
        Assert.True(list[0].StartsAt > list[1].StartsAt);
        Assert.Equal("д-р Иван Петров", list[0].VeterinarianName);
    }

    [Fact]
    public async Task GetForVetAsync_ReturnsOnlyThatDayInOrder()
    {
        using var db = TestDb.Create();
        var owner = db.AddUser();
        var vet = db.AddVet();
        var service = CreateService(db);
        await service.BookAsync(owner.Id, Booking(db.AddPet(owner.Id, "А"), vet, Tuesday.ToDateTime(new TimeOnly(15, 0))));
        await service.BookAsync(owner.Id, Booking(db.AddPet(owner.Id, "Б"), vet, Tuesday.ToDateTime(new TimeOnly(9, 0))));
        await service.BookAsync(owner.Id, Booking(db.AddPet(owner.Id, "В"), vet, Tuesday.AddDays(1).ToDateTime(new TimeOnly(9, 0))));

        var list = await service.GetForVetAsync(vet.Id, Tuesday);

        Assert.Equal(new[] { "Б", "А" }, list.Select(a => a.PetName));
    }

    [Fact]
    public async Task GetForVetByIdAsync_OtherVetsAppointment_ReturnsNull()
    {
        using var db = TestDb.Create();
        var owner = db.AddUser();
        var vet = db.AddVet();
        var service = CreateService(db);
        var id = await service.BookAsync(owner.Id, Booking(db.AddPet(owner.Id), vet, Tuesday.ToDateTime(new TimeOnly(9, 0))));

        Assert.NotNull(await service.GetForVetByIdAsync(id, vet.Id));
        Assert.Null(await service.GetForVetByIdAsync(id, db.AddVet("Елена", "Колева").Id));
    }
}
