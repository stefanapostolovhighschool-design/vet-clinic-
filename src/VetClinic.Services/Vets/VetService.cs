using Microsoft.EntityFrameworkCore;
using VetClinic.Data;
using VetClinic.Services.Models;

namespace VetClinic.Services.Vets;

public interface IVetService
{
    Task<IReadOnlyList<VetListItem>> GetAllAsync();

    Task<IReadOnlyList<NamedItem>> GetOptionsAsync();

    Task<int?> GetIdByUserIdAsync(string userId);
}

public class VetService : IVetService
{
    private readonly VetClinicDbContext db;

    public VetService(VetClinicDbContext db)
    {
        this.db = db;
    }

    public async Task<IReadOnlyList<VetListItem>> GetAllAsync()
    {
        var vets = await db.Veterinarians
            .OrderBy(v => v.User.LastName)
            .ThenBy(v => v.User.FirstName)
            .Select(v => new
            {
                v.Id,
                FullName = v.User.FirstName + " " + v.User.LastName,
                v.Specialization,
                v.Bio,
                Schedule = v.WorkSchedules
                    .Select(w => new ScheduleItem(w.DayOfWeek, w.StartTime, w.EndTime))
                    .ToList(),
            })
            .ToListAsync();

        // Monday first, Sunday last.
        return vets
            .Select(v => new VetListItem(
                v.Id,
                v.FullName,
                v.Specialization,
                v.Bio,
                v.Schedule.OrderBy(s => ((int)s.DayOfWeek + 6) % 7).ToList()))
            .ToList();
    }

    public async Task<IReadOnlyList<NamedItem>> GetOptionsAsync() =>
        await db.Veterinarians
            .OrderBy(v => v.User.LastName)
            .Select(v => new NamedItem(v.Id, "д-р " + v.User.FirstName + " " + v.User.LastName))
            .ToListAsync();

    public async Task<int?> GetIdByUserIdAsync(string userId) =>
        await db.Veterinarians
            .Where(v => v.UserId == userId)
            .Select(v => (int?)v.Id)
            .FirstOrDefaultAsync();
}
