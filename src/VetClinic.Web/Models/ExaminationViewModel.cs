using VetClinic.Services.Models;

namespace VetClinic.Web.Models;

public class ExaminationViewModel
{
    public AppointmentListItem Appointment { get; set; } = null!;

    public ExaminationInputModel Input { get; set; } = new();

    public IReadOnlyList<NamedItem> Medications { get; set; } = [];

    public IReadOnlyList<NamedItem> Vaccines { get; set; } = [];
}
