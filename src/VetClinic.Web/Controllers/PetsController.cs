using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using VetClinic.Data.Enums;
using VetClinic.Data.Seeding;
using VetClinic.Services.Common;
using VetClinic.Services.Models;
using VetClinic.Services.Pets;
using VetClinic.Services.ReferenceData;
using VetClinic.Web.Infrastructure;

namespace VetClinic.Web.Controllers;

[Authorize]
public class PetsController : Controller
{
    private readonly IPetService petService;
    private readonly IReferenceDataService referenceData;

    public PetsController(IPetService petService, IReferenceDataService referenceData)
    {
        this.petService = petService;
        this.referenceData = referenceData;
    }

    [Authorize(Roles = Roles.Owner)]
    public async Task<IActionResult> Index() =>
        View(await petService.GetByOwnerAsync(User.GetUserId()));

    /// <summary>Medical record: visible to the pet's owner, to vets and to administrators.</summary>
    public async Task<IActionResult> Details(int id)
    {
        var record = await petService.GetRecordAsync(id);
        var isStaff = User.IsInRole(Roles.Vet) || User.IsInRole(Roles.Admin);
        if (record is null || (!isStaff && record.OwnerId != User.GetUserId()))
        {
            return NotFound();
        }

        return View(record);
    }

    [Authorize(Roles = Roles.Owner)]
    public async Task<IActionResult> Create()
    {
        await LoadOptionsAsync();
        return View(new PetInputModel());
    }

    [HttpPost]
    [Authorize(Roles = Roles.Owner)]
    public async Task<IActionResult> Create(PetInputModel input)
    {
        if (ModelState.IsValid)
        {
            try
            {
                await petService.CreateAsync(User.GetUserId(), input);
                TempData[TempDataKeys.Success] = $"{input.Name.Trim()} е добавен.";
                return RedirectToAction(nameof(Index));
            }
            catch (BusinessRuleException ex)
            {
                ModelState.AddModelError(string.Empty, ex.Message);
            }
        }

        await LoadOptionsAsync();
        return View(input);
    }

    [Authorize(Roles = Roles.Owner)]
    public async Task<IActionResult> Edit(int id)
    {
        var input = await petService.GetForEditAsync(id, User.GetUserId());
        if (input is null)
        {
            return NotFound();
        }

        await LoadOptionsAsync();
        return View(input);
    }

    [HttpPost]
    [Authorize(Roles = Roles.Owner)]
    public async Task<IActionResult> Edit(int id, PetInputModel input)
    {
        if (ModelState.IsValid)
        {
            try
            {
                if (!await petService.UpdateAsync(id, User.GetUserId(), input))
                {
                    return NotFound();
                }

                TempData[TempDataKeys.Success] = "Промените са запазени.";
                return RedirectToAction(nameof(Index));
            }
            catch (BusinessRuleException ex)
            {
                ModelState.AddModelError(string.Empty, ex.Message);
            }
        }

        await LoadOptionsAsync();
        return View(input);
    }

    [HttpPost]
    [Authorize(Roles = Roles.Owner)]
    public async Task<IActionResult> Delete(int id)
    {
        try
        {
            if (!await petService.DeleteAsync(id, User.GetUserId()))
            {
                return NotFound();
            }

            TempData[TempDataKeys.Success] = "Любимецът е изтрит.";
        }
        catch (BusinessRuleException ex)
        {
            TempData[TempDataKeys.Error] = ex.Message;
        }

        return RedirectToAction(nameof(Index));
    }

    private async Task LoadOptionsAsync()
    {
        ViewBag.Species = new SelectList(await referenceData.GetSpeciesOptionsAsync(), nameof(NamedItem.Id), nameof(NamedItem.Name));
        ViewBag.Sexes = Enum.GetValues<PetSex>()
            .Select(s => new SelectListItem(DisplayText.Sex(s), s.ToString()))
            .ToList();
    }
}
