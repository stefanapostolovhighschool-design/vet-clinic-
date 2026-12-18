using VetClinic.Services.Models;

namespace VetClinic.Web.Areas.Admin.Models;

public class ReferenceDataViewModel
{
    public ReferenceDataOverview Overview { get; set; } = null!;

    public SpeciesInputModel NewSpecies { get; set; } = new();

    public VaccineInputModel NewVaccine { get; set; } = new();

    public MedicationInputModel NewMedication { get; set; } = new();
}
