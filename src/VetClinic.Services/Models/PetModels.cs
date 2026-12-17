using System.ComponentModel.DataAnnotations;
using VetClinic.Data.Enums;

namespace VetClinic.Services.Models;

public class PetInputModel
{
    [Required(ErrorMessage = "Името е задължително.")]
    [StringLength(50, ErrorMessage = "Името трябва да е до {1} символа.")]
    [Display(Name = "Име")]
    public string Name { get; set; } = string.Empty;

    [Range(1, int.MaxValue, ErrorMessage = "Изберете вид.")]
    [Display(Name = "Вид")]
    public int SpeciesId { get; set; }

    [StringLength(50, ErrorMessage = "Породата трябва да е до {1} символа.")]
    [Display(Name = "Порода")]
    public string? Breed { get; set; }

    [DataType(DataType.Date)]
    [Display(Name = "Дата на раждане")]
    public DateOnly? DateOfBirth { get; set; }

    [Display(Name = "Пол")]
    public PetSex Sex { get; set; }

    [Range(typeof(decimal), "0.01", "999.99", ErrorMessage = "Теглото трябва да е между {1} и {2} кг.")]
    [Display(Name = "Тегло (кг)")]
    public decimal? WeightKg { get; set; }
}

public record PetListItem(int Id, string Name, string SpeciesName, string? Breed, DateOnly? DateOfBirth, PetSex Sex, decimal? WeightKg);

public record PrescriptionItem(string MedicationName, string Dosage, string? Instructions);

public record ExaminationItem(
    int Id,
    DateTime ExaminedOn,
    string VeterinarianName,
    string? Complaint,
    string Diagnosis,
    string? Notes,
    IReadOnlyList<PrescriptionItem> Prescriptions);

public record VaccinationItem(string VaccineName, DateOnly AdministeredOn, DateOnly NextDueOn, string VeterinarianName, string? BatchNumber);

public record PetRecordModel(
    int Id,
    string Name,
    string SpeciesName,
    string? Breed,
    DateOnly? DateOfBirth,
    PetSex Sex,
    decimal? WeightKg,
    string OwnerId,
    string OwnerName,
    IReadOnlyList<ExaminationItem> Examinations,
    IReadOnlyList<VaccinationItem> Vaccinations);
