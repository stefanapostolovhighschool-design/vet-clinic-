using System.ComponentModel.DataAnnotations;
using VetClinic.Data.Enums;

namespace VetClinic.Services.Models;

public class BookAppointmentInputModel
{
    [Range(1, int.MaxValue, ErrorMessage = "Изберете любимец.")]
    [Display(Name = "Любимец")]
    public int PetId { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "Изберете ветеринарен лекар.")]
    [Display(Name = "Ветеринарен лекар")]
    public int VeterinarianId { get; set; }

    [DataType(DataType.Date)]
    [Display(Name = "Дата")]
    public DateOnly? Date { get; set; }

    [Required(ErrorMessage = "Изберете свободен час.")]
    [Display(Name = "Час")]
    public DateTime? StartsAt { get; set; }

    [StringLength(500, ErrorMessage = "Причината трябва да е до {1} символа.")]
    [Display(Name = "Причина за посещението")]
    public string? Reason { get; set; }
}

public record AppointmentListItem(
    int Id,
    DateTime StartsAt,
    int DurationMinutes,
    int PetId,
    string PetName,
    string SpeciesName,
    string VeterinarianName,
    string OwnerName,
    string? Reason,
    AppointmentStatus Status,
    bool HasExamination);
