using System.ComponentModel.DataAnnotations;

namespace VetClinic.Services.Models;

public class ExaminationInputModel
{
    public int AppointmentId { get; set; }

    [StringLength(1000, ErrorMessage = "Оплакването трябва да е до {1} символа.")]
    [Display(Name = "Оплакване")]
    public string? Complaint { get; set; }

    [Required(ErrorMessage = "Диагнозата е задължителна.")]
    [StringLength(1000, ErrorMessage = "Диагнозата трябва да е до {1} символа.")]
    [Display(Name = "Диагноза")]
    public string Diagnosis { get; set; } = string.Empty;

    [StringLength(2000, ErrorMessage = "Бележките трябва да са до {1} символа.")]
    [Display(Name = "Бележки")]
    public string? Notes { get; set; }

    [Display(Name = "Медикамент")]
    public int? MedicationId { get; set; }

    [StringLength(100, ErrorMessage = "Дозировката трябва да е до {1} символа.")]
    [Display(Name = "Дозировка")]
    public string? Dosage { get; set; }

    [StringLength(500, ErrorMessage = "Указанията трябва да са до {1} символа.")]
    [Display(Name = "Указания")]
    public string? Instructions { get; set; }

    [Display(Name = "Поставена ваксина")]
    public int? VaccineId { get; set; }

    [StringLength(50, ErrorMessage = "Партидният номер трябва да е до {1} символа.")]
    [Display(Name = "Партиден номер")]
    public string? BatchNumber { get; set; }
}
