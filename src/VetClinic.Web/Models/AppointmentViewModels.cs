using VetClinic.Services.Models;

namespace VetClinic.Web.Models;

public class BookAppointmentViewModel
{
    public BookAppointmentInputModel Input { get; set; } = new();

    public IReadOnlyList<NamedItem> Pets { get; set; } = [];

    public IReadOnlyList<NamedItem> Vets { get; set; } = [];

    /// <summary>Free start times for the chosen vet and day (empty until both are chosen).</summary>
    public IReadOnlyList<DateTime> FreeSlots { get; set; } = [];

    public DateOnly MinDate { get; set; }

    public DateOnly MaxDate { get; set; }
}

public class VetScheduleViewModel
{
    public DateOnly Date { get; set; }

    public IReadOnlyList<AppointmentListItem> Appointments { get; set; } = [];
}
