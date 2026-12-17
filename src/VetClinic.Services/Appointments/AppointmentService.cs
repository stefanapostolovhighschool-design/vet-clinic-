using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;
using VetClinic.Data;
using VetClinic.Data.Entities;
using VetClinic.Data.Enums;
using VetClinic.Services.Common;
using VetClinic.Services.Models;

namespace VetClinic.Services.Appointments;

public interface IAppointmentService
{
    /// <summary>Free start times for a vet on a given day, based on the vet's work schedule.</summary>
    Task<IReadOnlyList<DateTime>> GetFreeSlotsAsync(int veterinarianId, DateOnly date);

    Task<int> BookAsync(string ownerId, BookAppointmentInputModel input);

    Task CancelAsync(int appointmentId, string ownerId);

    Task<IReadOnlyList<AppointmentListItem>> GetForOwnerAsync(string ownerId);

    Task<IReadOnlyList<AppointmentListItem>> GetForVetAsync(int veterinarianId, DateOnly date);

    Task<AppointmentListItem?> GetForVetByIdAsync(int appointmentId, int veterinarianId);
}

public class AppointmentService : IAppointmentService
{
    public const int SlotMinutes = 30;

    private static readonly Expression<Func<Appointment, AppointmentListItem>> ToListItem = a => new AppointmentListItem(
        a.Id,
        a.StartsAt,
        a.DurationMinutes,
        a.PetId,
        a.Pet.Name,
        a.Pet.Species.Name,
        "д-р " + a.Veterinarian.User.FirstName + " " + a.Veterinarian.User.LastName,
        a.Pet.Owner.FirstName + " " + a.Pet.Owner.LastName,
        a.Reason,
        a.Status,
        a.Examination != null);

    private readonly VetClinicDbContext db;
    private readonly TimeProvider timeProvider;

    public AppointmentService(VetClinicDbContext db, TimeProvider timeProvider)
    {
        this.db = db;
        this.timeProvider = timeProvider;
    }

    private DateTime Now => timeProvider.GetLocalNow().DateTime;

    public async Task<IReadOnlyList<DateTime>> GetFreeSlotsAsync(int veterinarianId, DateOnly date)
    {
        var schedule = await db.WorkSchedules
            .Where(w => w.VeterinarianId == veterinarianId && w.DayOfWeek == date.DayOfWeek)
            .FirstOrDefaultAsync();
        if (schedule is null)
        {
            return [];
        }

        var dayStart = date.ToDateTime(TimeOnly.MinValue);
        var dayEnd = dayStart.AddDays(1);
        var taken = await db.Appointments
            .Where(a => a.VeterinarianId == veterinarianId
                && a.Status == AppointmentStatus.Scheduled
                && a.StartsAt >= dayStart
                && a.StartsAt < dayEnd)
            .Select(a => new { a.StartsAt, a.DurationMinutes })
            .ToListAsync();

        var now = Now;
        var slots = new List<DateTime>();
        var end = date.ToDateTime(schedule.EndTime);
        for (var start = date.ToDateTime(schedule.StartTime); start.AddMinutes(SlotMinutes) <= end; start = start.AddMinutes(SlotMinutes))
        {
            var slotEnd = start.AddMinutes(SlotMinutes);
            var overlaps = taken.Any(t => t.StartsAt < slotEnd && t.StartsAt.AddMinutes(t.DurationMinutes) > start);
            if (start > now && !overlaps)
            {
                slots.Add(start);
            }
        }

        return slots;
    }

    public async Task<int> BookAsync(string ownerId, BookAppointmentInputModel input)
    {
        if (input.StartsAt is not { } startsAt)
        {
            throw new BusinessRuleException("Изберете свободен час.");
        }

        if (!await db.Pets.AnyAsync(p => p.Id == input.PetId && p.OwnerId == ownerId))
        {
            throw new BusinessRuleException("Любимецът не е намерен.");
        }

        if (!await db.Veterinarians.AnyAsync(v => v.Id == input.VeterinarianId))
        {
            throw new BusinessRuleException("Ветеринарният лекар не е намерен.");
        }

        var freeSlots = await GetFreeSlotsAsync(input.VeterinarianId, DateOnly.FromDateTime(startsAt));
        if (!freeSlots.Contains(startsAt))
        {
            throw new BusinessRuleException("Избраният час не е свободен. Моля, изберете друг.");
        }

        var endsAt = startsAt.AddMinutes(SlotMinutes);
        var petIsBusy = await db.Appointments.AnyAsync(a => a.PetId == input.PetId
            && a.Status == AppointmentStatus.Scheduled
            && a.StartsAt < endsAt
            && a.StartsAt.AddMinutes(a.DurationMinutes) > startsAt);
        if (petIsBusy)
        {
            throw new BusinessRuleException("Любимецът вече има записан час по това време.");
        }

        var appointment = new Appointment
        {
            PetId = input.PetId,
            VeterinarianId = input.VeterinarianId,
            StartsAt = startsAt,
            DurationMinutes = SlotMinutes,
            Reason = string.IsNullOrWhiteSpace(input.Reason) ? null : input.Reason.Trim(),
            Status = AppointmentStatus.Scheduled,
            CreatedOn = Now,
        };
        db.Appointments.Add(appointment);

        try
        {
            await db.SaveChangesAsync();
        }
        catch (DbUpdateException)
        {
            // Another booking took the same slot at the same moment (unique index).
            throw new BusinessRuleException("Избраният час току-що беше зает. Моля, изберете друг.");
        }

        return appointment.Id;
    }

    public async Task CancelAsync(int appointmentId, string ownerId)
    {
        var appointment = await db.Appointments
            .FirstOrDefaultAsync(a => a.Id == appointmentId && a.Pet.OwnerId == ownerId)
            ?? throw new BusinessRuleException("Часът не е намерен.");

        if (appointment.Status != AppointmentStatus.Scheduled)
        {
            throw new BusinessRuleException("Само предстоящи часове могат да бъдат отменени.");
        }

        if (appointment.StartsAt <= Now)
        {
            throw new BusinessRuleException("Минал час не може да бъде отменен.");
        }

        appointment.Status = AppointmentStatus.Cancelled;
        appointment.CancelledOn = Now;
        await db.SaveChangesAsync();
    }

    public async Task<IReadOnlyList<AppointmentListItem>> GetForOwnerAsync(string ownerId) =>
        await db.Appointments
            .Where(a => a.Pet.OwnerId == ownerId)
            .OrderByDescending(a => a.StartsAt)
            .Select(ToListItem)
            .ToListAsync();

    public async Task<IReadOnlyList<AppointmentListItem>> GetForVetAsync(int veterinarianId, DateOnly date)
    {
        var dayStart = date.ToDateTime(TimeOnly.MinValue);
        var dayEnd = dayStart.AddDays(1);
        return await db.Appointments
            .Where(a => a.VeterinarianId == veterinarianId && a.StartsAt >= dayStart && a.StartsAt < dayEnd)
            .OrderBy(a => a.StartsAt)
            .Select(ToListItem)
            .ToListAsync();
    }

    public async Task<AppointmentListItem?> GetForVetByIdAsync(int appointmentId, int veterinarianId) =>
        await db.Appointments
            .Where(a => a.Id == appointmentId && a.VeterinarianId == veterinarianId)
            .Select(ToListItem)
            .FirstOrDefaultAsync();
}
