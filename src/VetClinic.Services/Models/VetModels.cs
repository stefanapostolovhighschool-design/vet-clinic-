namespace VetClinic.Services.Models;

public record ScheduleItem(DayOfWeek DayOfWeek, TimeOnly StartTime, TimeOnly EndTime);

public record VetListItem(int Id, string FullName, string? Specialization, string? Bio, IReadOnlyList<ScheduleItem> Schedule);
