using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VetClinic.Data.Enums;
using VetClinic.Data.Seeding;
using VetClinic.Services.Appointments;
using VetClinic.Services.Common;
using VetClinic.Services.Examinations;
using VetClinic.Services.Models;
using VetClinic.Services.ReferenceData;
using VetClinic.Services.Vets;
using VetClinic.Web.Infrastructure;
using VetClinic.Web.Models;

namespace VetClinic.Web.Controllers;

[Authorize(Roles = Roles.Vet)]
public class ExaminationsController : Controller
{
    private readonly IExaminationService examinationService;
    private readonly IAppointmentService appointmentService;
    private readonly IReferenceDataService referenceData;
    private readonly IVetService vetService;

    public ExaminationsController(
        IExaminationService examinationService,
        IAppointmentService appointmentService,
        IReferenceDataService referenceData,
        IVetService vetService)
    {
        this.examinationService = examinationService;
        this.appointmentService = appointmentService;
        this.referenceData = referenceData;
        this.vetService = vetService;
    }

    public async Task<IActionResult> Create(int appointmentId)
    {
        var vetId = await vetService.GetIdByUserIdAsync(User.GetUserId());
        if (vetId is null)
        {
            return Forbid();
        }

        var appointment = await appointmentService.GetForVetByIdAsync(appointmentId, vetId.Value);
        if (appointment is null)
        {
            return NotFound();
        }

        if (appointment.HasExamination || appointment.Status == AppointmentStatus.Cancelled)
        {
            TempData[TempDataKeys.Error] = appointment.HasExamination
                ? "За този час вече има записан преглед."
                : "Отменен час не може да има преглед.";
            return RedirectToAction("Schedule", "Appointments", new { date = appointment.StartsAt.ToString("yyyy-MM-dd") });
        }

        var input = new ExaminationInputModel { AppointmentId = appointmentId, Complaint = appointment.Reason };
        return View(await BuildAsync(appointment, input));
    }

    [HttpPost]
    public async Task<IActionResult> Create([Bind(Prefix = "Input")] ExaminationInputModel input)
    {
        var vetId = await vetService.GetIdByUserIdAsync(User.GetUserId());
        if (vetId is null)
        {
            return Forbid();
        }

        var appointment = await appointmentService.GetForVetByIdAsync(input.AppointmentId, vetId.Value);
        if (appointment is null)
        {
            return NotFound();
        }

        if (ModelState.IsValid)
        {
            try
            {
                await examinationService.CreateAsync(vetId.Value, input);
                TempData[TempDataKeys.Success] = $"Прегледът на {appointment.PetName} е записан.";
                return RedirectToAction("Details", "Pets", new { id = appointment.PetId });
            }
            catch (BusinessRuleException ex)
            {
                ModelState.AddModelError(string.Empty, ex.Message);
            }
        }

        return View(await BuildAsync(appointment, input));
    }

    private async Task<ExaminationViewModel> BuildAsync(AppointmentListItem appointment, ExaminationInputModel input) => new()
    {
        Appointment = appointment,
        Input = input,
        Medications = await referenceData.GetMedicationOptionsAsync(),
        Vaccines = await referenceData.GetVaccineOptionsAsync(),
    };
}
