using Microsoft.EntityFrameworkCore;
using VetClinic.Data;
using VetClinic.Data.Entities;
using VetClinic.Data.Enums;
using VetClinic.Services.Common;
using VetClinic.Services.Models;
using VetClinic.Services.Vaccinations;

namespace VetClinic.Services.Examinations;

public interface IExaminationService
{
    /// <summary>
    /// Records the examination for an appointment of the given vet, with an optional
    /// prescription and vaccination, and marks the appointment as completed.
    /// </summary>
    Task<int> CreateAsync(int veterinarianId, ExaminationInputModel input);
}

public class ExaminationService : IExaminationService
{
    private readonly VetClinicDbContext db;
    private readonly TimeProvider timeProvider;

    public ExaminationService(VetClinicDbContext db, TimeProvider timeProvider)
    {
        this.db = db;
        this.timeProvider = timeProvider;
    }

    public async Task<int> CreateAsync(int veterinarianId, ExaminationInputModel input)
    {
        var now = timeProvider.GetLocalNow().DateTime;
        var today = DateOnly.FromDateTime(now);

        var appointment = await db.Appointments
            .Include(a => a.Examination)
            .FirstOrDefaultAsync(a => a.Id == input.AppointmentId && a.VeterinarianId == veterinarianId)
            ?? throw new BusinessRuleException("Часът не е намерен.");

        if (appointment.Status == AppointmentStatus.Cancelled)
        {
            throw new BusinessRuleException("Отменен час не може да има преглед.");
        }

        if (appointment.Examination is not null)
        {
            throw new BusinessRuleException("За този час вече има записан преглед.");
        }

        if (DateOnly.FromDateTime(appointment.StartsAt) > today)
        {
            throw new BusinessRuleException("Прегледът се попълва в деня на часа или след него.");
        }

        var examination = new Examination
        {
            PetId = appointment.PetId,
            VeterinarianId = veterinarianId,
            AppointmentId = appointment.Id,
            ExaminedOn = now,
            Complaint = Clean(input.Complaint),
            Diagnosis = input.Diagnosis.Trim(),
            Notes = Clean(input.Notes),
        };

        await AddPrescriptionAsync(examination, input);
        await AddVaccinationAsync(appointment.PetId, veterinarianId, today, input);

        appointment.Status = AppointmentStatus.Completed;
        db.Examinations.Add(examination);
        await db.SaveChangesAsync();
        return examination.Id;
    }

    private async Task AddPrescriptionAsync(Examination examination, ExaminationInputModel input)
    {
        var dosage = Clean(input.Dosage);
        if (input.MedicationId is null)
        {
            if (dosage is not null)
            {
                throw new BusinessRuleException("Изберете медикамент за въведената дозировка.");
            }

            return;
        }

        if (!await db.Medications.AnyAsync(m => m.Id == input.MedicationId))
        {
            throw new BusinessRuleException("Избраният медикамент не съществува.");
        }

        if (dosage is null)
        {
            throw new BusinessRuleException("Въведете дозировка за медикамента.");
        }

        examination.Prescriptions.Add(new Prescription
        {
            MedicationId = input.MedicationId.Value,
            Dosage = dosage,
            Instructions = Clean(input.Instructions),
        });
    }

    private async Task AddVaccinationAsync(int petId, int veterinarianId, DateOnly today, ExaminationInputModel input)
    {
        if (input.VaccineId is null)
        {
            return;
        }

        var validityMonths = await db.Vaccines
            .Where(v => v.Id == input.VaccineId)
            .Select(v => (int?)v.ValidityMonths)
            .FirstOrDefaultAsync()
            ?? throw new BusinessRuleException("Избраната ваксина не съществува.");

        db.Vaccinations.Add(new Vaccination
        {
            PetId = petId,
            VeterinarianId = veterinarianId,
            VaccineId = input.VaccineId.Value,
            AdministeredOn = today,
            NextDueOn = VaccinationSchedule.CalculateNextDueDate(today, validityMonths),
            BatchNumber = Clean(input.BatchNumber),
        });
    }

    private static string? Clean(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
