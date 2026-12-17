using System.ComponentModel.DataAnnotations;

namespace VetClinic.Services.Models;

public class SpeciesInputModel
{
    [Required(ErrorMessage = "Името е задължително.")]
    [StringLength(50, ErrorMessage = "Името трябва да е до {1} символа.")]
    [Display(Name = "Вид")]
    public string Name { get; set; } = string.Empty;
}

public class VaccineInputModel
{
    [Required(ErrorMessage = "Името е задължително.")]
    [StringLength(100, ErrorMessage = "Името трябва да е до {1} символа.")]
    [Display(Name = "Ваксина")]
    public string Name { get; set; } = string.Empty;

    [Range(1, 60, ErrorMessage = "Валидността трябва да е между {1} и {2} месеца.")]
    [Display(Name = "Валидност (месеци)")]
    public int ValidityMonths { get; set; } = 12;
}

public class MedicationInputModel
{
    [Required(ErrorMessage = "Името е задължително.")]
    [StringLength(100, ErrorMessage = "Името трябва да е до {1} символа.")]
    [Display(Name = "Медикамент")]
    public string Name { get; set; } = string.Empty;

    [StringLength(500, ErrorMessage = "Описанието трябва да е до {1} символа.")]
    [Display(Name = "Описание")]
    public string? Description { get; set; }
}

public record ReferenceItem(int Id, string Name, string? Details, int UsageCount);

public record ReferenceDataOverview(
    IReadOnlyList<ReferenceItem> Species,
    IReadOnlyList<ReferenceItem> Vaccines,
    IReadOnlyList<ReferenceItem> Medications);
