using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VetClinic.Data.Seeding;
using VetClinic.Services.Common;
using VetClinic.Services.Models;
using VetClinic.Services.ReferenceData;
using VetClinic.Web.Areas.Admin.Models;
using VetClinic.Web.Infrastructure;

namespace VetClinic.Web.Areas.Admin.Controllers;

/// <summary>Species, vaccines and medications (номенклатури), managed by the administrator.</summary>
[Area("Admin")]
[Authorize(Roles = Roles.Admin)]
public class ReferenceDataController : Controller
{
    private readonly IReferenceDataService referenceData;

    public ReferenceDataController(IReferenceDataService referenceData)
    {
        this.referenceData = referenceData;
    }

    public async Task<IActionResult> Index() => View(await BuildAsync());

    [HttpPost]
    public Task<IActionResult> AddSpecies([Bind(Prefix = nameof(ReferenceDataViewModel.NewSpecies))] SpeciesInputModel input) =>
        AddAsync(() => referenceData.AddSpeciesAsync(input), m => m.NewSpecies = input, $"Видът „{input.Name.Trim()}“ е добавен.");

    [HttpPost]
    public Task<IActionResult> AddVaccine([Bind(Prefix = nameof(ReferenceDataViewModel.NewVaccine))] VaccineInputModel input) =>
        AddAsync(() => referenceData.AddVaccineAsync(input), m => m.NewVaccine = input, $"Ваксината „{input.Name.Trim()}“ е добавена.");

    [HttpPost]
    public Task<IActionResult> AddMedication([Bind(Prefix = nameof(ReferenceDataViewModel.NewMedication))] MedicationInputModel input) =>
        AddAsync(() => referenceData.AddMedicationAsync(input), m => m.NewMedication = input, $"Медикаментът „{input.Name.Trim()}“ е добавен.");

    [HttpPost]
    public Task<IActionResult> DeleteSpecies(int id) => DeleteAsync(() => referenceData.DeleteSpeciesAsync(id));

    [HttpPost]
    public Task<IActionResult> DeleteVaccine(int id) => DeleteAsync(() => referenceData.DeleteVaccineAsync(id));

    [HttpPost]
    public Task<IActionResult> DeleteMedication(int id) => DeleteAsync(() => referenceData.DeleteMedicationAsync(id));

    private async Task<IActionResult> AddAsync(Func<Task> add, Action<ReferenceDataViewModel> keepInput, string successMessage)
    {
        if (ModelState.IsValid)
        {
            try
            {
                await add();
                TempData[TempDataKeys.Success] = successMessage;
                return RedirectToAction(nameof(Index));
            }
            catch (BusinessRuleException ex)
            {
                ModelState.AddModelError(string.Empty, ex.Message);
            }
        }

        var model = await BuildAsync();
        keepInput(model);
        return View(nameof(Index), model);
    }

    private async Task<IActionResult> DeleteAsync(Func<Task<bool>> delete)
    {
        try
        {
            if (!await delete())
            {
                return NotFound();
            }

            TempData[TempDataKeys.Success] = "Записът е изтрит.";
        }
        catch (BusinessRuleException ex)
        {
            TempData[TempDataKeys.Error] = ex.Message;
        }

        return RedirectToAction(nameof(Index));
    }

    private async Task<ReferenceDataViewModel> BuildAsync() => new() { Overview = await referenceData.GetOverviewAsync() };
}
