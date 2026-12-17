using Microsoft.EntityFrameworkCore;
using VetClinic.Data;
using VetClinic.Data.Entities;
using VetClinic.Services.Common;
using VetClinic.Services.Models;

namespace VetClinic.Services.Pets;

public interface IPetService
{
    Task<IReadOnlyList<PetListItem>> GetByOwnerAsync(string ownerId);

    Task<IReadOnlyList<NamedItem>> GetOptionsForOwnerAsync(string ownerId);

    Task<PetInputModel?> GetForEditAsync(int id, string ownerId);

    Task<int> CreateAsync(string ownerId, PetInputModel input);

    Task<bool> UpdateAsync(int id, string ownerId, PetInputModel input);

    Task<bool> DeleteAsync(int id, string ownerId);

    Task<PetRecordModel?> GetRecordAsync(int id);
}

public class PetService : IPetService
{
    private readonly VetClinicDbContext db;

    public PetService(VetClinicDbContext db)
    {
        this.db = db;
    }

    public async Task<IReadOnlyList<PetListItem>> GetByOwnerAsync(string ownerId) =>
        await db.Pets
            .Where(p => p.OwnerId == ownerId)
            .OrderBy(p => p.Name)
            .Select(p => new PetListItem(p.Id, p.Name, p.Species.Name, p.Breed, p.DateOfBirth, p.Sex, p.WeightKg))
            .ToListAsync();

    public async Task<IReadOnlyList<NamedItem>> GetOptionsForOwnerAsync(string ownerId) =>
        await db.Pets
            .Where(p => p.OwnerId == ownerId)
            .OrderBy(p => p.Name)
            .Select(p => new NamedItem(p.Id, p.Name))
            .ToListAsync();

    public async Task<PetInputModel?> GetForEditAsync(int id, string ownerId) =>
        await db.Pets
            .Where(p => p.Id == id && p.OwnerId == ownerId)
            .Select(p => new PetInputModel
            {
                Name = p.Name,
                SpeciesId = p.SpeciesId,
                Breed = p.Breed,
                DateOfBirth = p.DateOfBirth,
                Sex = p.Sex,
                WeightKg = p.WeightKg,
            })
            .FirstOrDefaultAsync();

    public async Task<int> CreateAsync(string ownerId, PetInputModel input)
    {
        await EnsureSpeciesExistsAsync(input.SpeciesId);

        var pet = new Pet { OwnerId = ownerId };
        Apply(input, pet);
        db.Pets.Add(pet);
        await db.SaveChangesAsync();
        return pet.Id;
    }

    public async Task<bool> UpdateAsync(int id, string ownerId, PetInputModel input)
    {
        var pet = await db.Pets.FirstOrDefaultAsync(p => p.Id == id && p.OwnerId == ownerId);
        if (pet is null)
        {
            return false;
        }

        await EnsureSpeciesExistsAsync(input.SpeciesId);
        Apply(input, pet);
        await db.SaveChangesAsync();
        return true;
    }

    public async Task<bool> DeleteAsync(int id, string ownerId)
    {
        var pet = await db.Pets.FirstOrDefaultAsync(p => p.Id == id && p.OwnerId == ownerId);
        if (pet is null)
        {
            return false;
        }

        var hasMedicalHistory = await db.Examinations.AnyAsync(e => e.PetId == id)
            || await db.Vaccinations.AnyAsync(v => v.PetId == id);
        if (hasMedicalHistory)
        {
            throw new BusinessRuleException("Любимецът има медицинско досие и не може да бъде изтрит.");
        }

        db.Pets.Remove(pet);
        await db.SaveChangesAsync();
        return true;
    }

    public async Task<PetRecordModel?> GetRecordAsync(int id)
    {
        var pet = await db.Pets
            .Where(p => p.Id == id)
            .Select(p => new
            {
                p.Id,
                p.Name,
                SpeciesName = p.Species.Name,
                p.Breed,
                p.DateOfBirth,
                p.Sex,
                p.WeightKg,
                p.OwnerId,
                OwnerName = p.Owner.FirstName + " " + p.Owner.LastName,
            })
            .FirstOrDefaultAsync();
        if (pet is null)
        {
            return null;
        }

        var examinations = await db.Examinations
            .Where(e => e.PetId == id)
            .OrderByDescending(e => e.ExaminedOn)
            .Select(e => new ExaminationItem(
                e.Id,
                e.ExaminedOn,
                e.Veterinarian.User.FirstName + " " + e.Veterinarian.User.LastName,
                e.Complaint,
                e.Diagnosis,
                e.Notes,
                e.Prescriptions
                    .Select(pr => new PrescriptionItem(pr.Medication.Name, pr.Dosage, pr.Instructions))
                    .ToList()))
            .ToListAsync();

        var vaccinations = await db.Vaccinations
            .Where(v => v.PetId == id)
            .OrderByDescending(v => v.AdministeredOn)
            .Select(v => new VaccinationItem(
                v.Vaccine.Name,
                v.AdministeredOn,
                v.NextDueOn,
                v.Veterinarian.User.FirstName + " " + v.Veterinarian.User.LastName,
                v.BatchNumber))
            .ToListAsync();

        return new PetRecordModel(
            pet.Id,
            pet.Name,
            pet.SpeciesName,
            pet.Breed,
            pet.DateOfBirth,
            pet.Sex,
            pet.WeightKg,
            pet.OwnerId,
            pet.OwnerName,
            examinations,
            vaccinations);
    }

    private async Task EnsureSpeciesExistsAsync(int speciesId)
    {
        if (!await db.Species.AnyAsync(s => s.Id == speciesId))
        {
            throw new BusinessRuleException("Избраният вид не съществува.");
        }
    }

    private static void Apply(PetInputModel input, Pet pet)
    {
        pet.Name = input.Name.Trim();
        pet.SpeciesId = input.SpeciesId;
        pet.Breed = string.IsNullOrWhiteSpace(input.Breed) ? null : input.Breed.Trim();
        pet.DateOfBirth = input.DateOfBirth;
        pet.Sex = input.Sex;
        pet.WeightKg = input.WeightKg;
    }
}
