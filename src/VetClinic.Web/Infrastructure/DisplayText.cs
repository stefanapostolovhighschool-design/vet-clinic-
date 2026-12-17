using VetClinic.Data.Enums;

namespace VetClinic.Web.Infrastructure;

/// <summary>Bulgarian names for days, statuses and dates shown in the views.</summary>
public static class DisplayText
{
    public static string Day(DayOfWeek day) => day switch
    {
        DayOfWeek.Monday => "Понеделник",
        DayOfWeek.Tuesday => "Вторник",
        DayOfWeek.Wednesday => "Сряда",
        DayOfWeek.Thursday => "Четвъртък",
        DayOfWeek.Friday => "Петък",
        DayOfWeek.Saturday => "Събота",
        _ => "Неделя",
    };

    public static string Status(AppointmentStatus status) => status switch
    {
        AppointmentStatus.Scheduled => "Предстоящ",
        AppointmentStatus.Completed => "Приключен",
        AppointmentStatus.Cancelled => "Отменен",
        _ => "Неявил се",
    };

    public static string StatusBadge(AppointmentStatus status) => status switch
    {
        AppointmentStatus.Scheduled => "bg-primary",
        AppointmentStatus.Completed => "bg-success",
        AppointmentStatus.Cancelled => "bg-secondary",
        _ => "bg-warning text-dark",
    };

    public static string Sex(PetSex sex) => sex switch
    {
        PetSex.Male => "Мъжки",
        PetSex.Female => "Женски",
        _ => "Неизвестен",
    };

    public static string Date(DateOnly? date) => date?.ToString("dd.MM.yyyy") ?? "—";

    public static string Date(DateTime date) => date.ToString("dd.MM.yyyy");

    public static string DateTime(DateTime date) => date.ToString("dd.MM.yyyy HH:mm");

    public static string Time(TimeOnly time) => time.ToString("HH:mm");

    public static string Time(DateTime time) => time.ToString("HH:mm");
}
