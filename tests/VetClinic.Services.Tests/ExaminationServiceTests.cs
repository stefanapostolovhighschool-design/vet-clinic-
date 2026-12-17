using Microsoft.EntityFrameworkCore;
using VetClinic.Data;
using VetClinic.Data.Entities;
using VetClinic.Data.Enums;
using VetClinic.Services.Common;
using VetClinic.Services.Examinations;
using VetClinic.Services.Models;

namespace VetClinic.Services.Tests;

public class ExaminationServiceTests
{
    private static readonly DateTime Now = new(2026, 12, 14, 12, 0, 0);

    private static ExaminationService CreateService(VetClinicDbContext db) => new(db, new FixedTimeProvider(Now));

    private static Appointment AddAppointment(VetClinicDbContext db, Veterinarian vet, DateTime startsAt, AppointmentStatus status = AppointmentStatus.Scheduled)
    {
        var pet = db.AddPet(db.AddUser().Id);
        var appointment = new Appointment { PetId = pet.Id, VeterinarianId = vet.Id, StartsAt = startsAt, DurationMinutes = 30, Status = status };
        db.Appointments.Add(appointment);
        db.SaveChanges();
        return appointment;
    }

    [Fact]
    public async Task CreateAsync_SavesExaminationPrescriptionAndVaccination()
    {
        using var db = TestDb.Create();
        var vet = db.AddVet();
        var appointment = AddAppointment(db, vet, Now.AddHours(-1));
        var input = new ExaminationInputModel
        {
            AppointmentId = appointment.Id,
            Complaint = "Куца",
            Diagnosis = "  Навяхване  ",
            MedicationId = 2,
            Dosage = "1 таблетка дневно",
            VaccineId = 1,
            BatchNumber = "B-123",
        };

        var id = await CreateService(db).CreateAsync(vet.Id, input);

        var exam = await db.Examinations.Include(e => e.Prescriptions).SingleAsync(e => e.Id == id);
        Assert.Equal("Навяхване", exam.Diagnosis);
        Assert.Equal(appointment.PetId, exam.PetId);
        Assert.Equal(Now, exam.ExaminedOn);
        Assert.Equal(2, Assert.Single(exam.Prescriptions).MedicationId);

        var vaccination = await db.Vaccinations.SingleAsync();
        Assert.Equal(new DateOnly(2026, 12, 14), vaccination.AdministeredOn);
        Assert.Equal(new DateOnly(2027, 12, 14), vaccination.NextDueOn);
        Assert.Equal("B-123", vaccination.BatchNumber);

        Assert.Equal(AppointmentStatus.Completed, (await db.Appointments.FindAsync(appointment.Id))!.Status);
    }

    [Fact]
    public async Task CreateAsync_DiagnosisOnly_SavesNoPrescriptionOrVaccination()
    {
        using var db = TestDb.Create();
        var vet = db.AddVet();
        var appointment = AddAppointment(db, vet, Now.AddHours(-1));

        await CreateService(db).CreateAsync(vet.Id, new ExaminationInputModel { AppointmentId = appointment.Id, Diagnosis = "Здрав" });

        Assert.Empty(db.Prescriptions);
        Assert.Empty(db.Vaccinations);
    }

    [Fact]
    public async Task CreateAsync_OtherVetsAppointment_Throws()
    {
        using var db = TestDb.Create();
        var appointment = AddAppointment(db, db.AddVet("Иван", "Петров"), Now.AddHours(-1));
        var otherVet = db.AddVet("Елена", "Колева");

        await Assert.ThrowsAsync<BusinessRuleException>(() => CreateService(db).CreateAsync(
            otherVet.Id, new ExaminationInputModel { AppointmentId = appointment.Id, Diagnosis = "Здрав" }));
    }

    [Fact]
    public async Task CreateAsync_CancelledAppointment_Throws()
    {
        using var db = TestDb.Create();
        var vet = db.AddVet();
        var appointment = AddAppointment(db, vet, Now.AddHours(-1), AppointmentStatus.Cancelled);

        await Assert.ThrowsAsync<BusinessRuleException>(() => CreateService(db).CreateAsync(
            vet.Id, new ExaminationInputModel { AppointmentId = appointment.Id, Diagnosis = "Здрав" }));
    }

    [Fact]
    public async Task CreateAsync_FutureDay_Throws()
    {
        using var db = TestDb.Create();
        var vet = db.AddVet();
        var appointment = AddAppointment(db, vet, Now.AddDays(1));

        await Assert.ThrowsAsync<BusinessRuleException>(() => CreateService(db).CreateAsync(
            vet.Id, new ExaminationInputModel { AppointmentId = appointment.Id, Diagnosis = "Здрав" }));
    }

    [Fact]
    public async Task CreateAsync_Twice_SecondThrows()
    {
        using var db = TestDb.Create();
        var vet = db.AddVet();
        var appointment = AddAppointment(db, vet, Now.AddHours(-1));
        var service = CreateService(db);
        await service.CreateAsync(vet.Id, new ExaminationInputModel { AppointmentId = appointment.Id, Diagnosis = "Здрав" });

        await Assert.ThrowsAsync<BusinessRuleException>(() => service.CreateAsync(
            vet.Id, new ExaminationInputModel { AppointmentId = appointment.Id, Diagnosis = "Здрав" }));
    }

    [Theory]
    [InlineData(2, null)]         // medication without dosage
    [InlineData(null, "2 пъти")] // dosage without medication
    [InlineData(999, "2 пъти")]   // unknown medication
    public async Task CreateAsync_InvalidPrescription_ThrowsAndSavesNothing(int? medicationId, string? dosage)
    {
        using var db = TestDb.Create();
        var vet = db.AddVet();
        var appointment = AddAppointment(db, vet, Now.AddHours(-1));
        var input = new ExaminationInputModel { AppointmentId = appointment.Id, Diagnosis = "Отит", MedicationId = medicationId, Dosage = dosage };

        await Assert.ThrowsAsync<BusinessRuleException>(() => CreateService(db).CreateAsync(vet.Id, input));
        Assert.Empty(db.Examinations);
        Assert.Equal(AppointmentStatus.Scheduled, (await db.Appointments.FindAsync(appointment.Id))!.Status);
    }

    [Fact]
    public async Task CreateAsync_UnknownVaccine_Throws()
    {
        using var db = TestDb.Create();
        var vet = db.AddVet();
        var appointment = AddAppointment(db, vet, Now.AddHours(-1));

        await Assert.ThrowsAsync<BusinessRuleException>(() => CreateService(db).CreateAsync(
            vet.Id, new ExaminationInputModel { AppointmentId = appointment.Id, Diagnosis = "Здрав", VaccineId = 999 }));
    }
}
