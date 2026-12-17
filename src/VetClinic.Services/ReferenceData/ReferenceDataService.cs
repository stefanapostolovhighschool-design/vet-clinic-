using Microsoft.EntityFrameworkCore;
using VetClinic.Data;
using VetClinic.Data.Entities;
using VetClinic.Services.Common;
using VetClinic.Services.Models;

namespace VetClinic.Services.ReferenceData;

/// <summary>Species, vaccines and medications used across the clinic (managed by the administrator).</summary>
public interface IReferenceDataService
{
    Task<ReferenceDataOverview> GetOverviewAsync();

    Task<IReadOnlyList<NamedItem>> GetSpeciesOptionsAsync();

    Task<IReadOnlyList<NamedItem>> GetVaccineOptionsAsync();

    Task<IReadOnlyList<NamedItem>> GetMedicationOptionsAsync();

    Task AddSpeciesAsync(SpeciesInputModel input);

    Task AddVaccineAsync(VaccineInputModel input);

    Task AddMedicationAsync(MedicationInputModel input);

    Task<bool> DeleteSpeciesAsync(int id);

    Task<bool> DeleteVaccineAsync(int id);

    Task<bool> DeleteMedicationAsync(int id);
}

public class ReferenceDataService : IReferenceDataService
{
    private const string InUseMessage = "Записът се използва и не може да бъде изтрит.";
    private const string DuplicateMessage = "Вече съществува запис с това име.";

    private readonly VetClinicDbContext db;

    public ReferenceDataService(VetClinicDbContext db)
    {
        this.db = db;
    }

    public async Task<ReferenceDataOverview> GetOverviewAsync()
    {
        var species = await db.Species
            .OrderBy(s => s.Name)
            .Select(s => new ReferenceItem(s.Id, s.Name, null, s.Pets.Count))
            .ToListAsync();
        var vaccines = await db.Vaccines
            .OrderBy(v => v.Name)
            .Select(v => new ReferenceItem(v.Id, v.Name, v.ValidityMonths + " мес.", v.Vaccinations.Count))
            .ToListAsync();
        var medications = await db.Medications
            .OrderBy(m => m.Name)
            .Select(m => new ReferenceItem(m.Id, m.Name, m.Description, m.Prescriptions.Count))
            .ToListAsync();
        return new ReferenceDataOverview(species, vaccines, medications);
    }

    public async Task<IReadOnlyList<NamedItem>> GetSpeciesOptionsAsync() =>
        await db.Species.OrderBy(s => s.Name).Select(s => new NamedItem(s.Id, s.Name)).ToListAsync();

    public async Task<IReadOnlyList<NamedItem>> GetVaccineOptionsAsync() =>
        await db.Vaccines.OrderBy(v => v.Name).Select(v => new NamedItem(v.Id, v.Name)).ToListAsync();

    public async Task<IReadOnlyList<NamedItem>> GetMedicationOptionsAsync() =>
        await db.Medications.OrderBy(m => m.Name).Select(m => new NamedItem(m.Id, m.Name)).ToListAsync();

    public async Task AddSpeciesAsync(SpeciesInputModel input)
    {
        var name = input.Name.Trim();
        if (await db.Species.AnyAsync(s => s.Name.ToLower() == name.ToLower()))
        {
            throw new BusinessRuleException(DuplicateMessage);
        }

        db.Species.Add(new Species { Name = name });
        await db.SaveChangesAsync();
    }

    public async Task AddVaccineAsync(VaccineInputModel input)
    {
        var name = input.Name.Trim();
        if (await db.Vaccines.AnyAsync(v => v.Name.ToLower() == name.ToLower()))
        {
            throw new BusinessRuleException(DuplicateMessage);
        }

        db.Vaccines.Add(new Vaccine { Name = name, ValidityMonths = input.ValidityMonths });
        await db.SaveChangesAsync();
    }

    public async Task AddMedicationAsync(MedicationInputModel input)
    {
        var name = input.Name.Trim();
        if (await db.Medications.AnyAsync(m => m.Name.ToLower() == name.ToLower()))
        {
            throw new BusinessRuleException(DuplicateMessage);
        }

        db.Medications.Add(new Medication
        {
            Name = name,
            Description = string.IsNullOrWhiteSpace(input.Description) ? null : input.Description.Trim(),
        });
        await db.SaveChangesAsync();
    }

    public async Task<bool> DeleteSpeciesAsync(int id)
    {
        var species = await db.Species.FindAsync(id);
        if (species is null)
        {
            return false;
        }

        if (await db.Pets.AnyAsync(p => p.SpeciesId == id))
        {
            throw new BusinessRuleException(InUseMessage);
        }

        db.Species.Remove(species);
        await db.SaveChangesAsync();
        return true;
    }

    public async Task<bool> DeleteVaccineAsync(int id)
    {
        var vaccine = await db.Vaccines.FindAsync(id);
        if (vaccine is null)
        {
            return false;
        }

        if (await db.Vaccinations.AnyAsync(v => v.VaccineId == id))
        {
            throw new BusinessRuleException(InUseMessage);
        }

        db.Vaccines.Remove(vaccine);
        await db.SaveChangesAsync();
        return true;
    }

    public async Task<bool> DeleteMedicationAsync(int id)
    {
        var medication = await db.Medications.FindAsync(id);
        if (medication is null)
        {
            return false;
        }

        if (await db.Prescriptions.AnyAsync(p => p.MedicationId == id))
        {
            throw new BusinessRuleException(InUseMessage);
        }

        db.Medications.Remove(medication);
        await db.SaveChangesAsync();
        return true;
    }
}
