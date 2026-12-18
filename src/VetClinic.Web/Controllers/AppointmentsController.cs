using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VetClinic.Data.Seeding;
using VetClinic.Services.Appointments;
using VetClinic.Services.Common;
using VetClinic.Services.Models;
using VetClinic.Services.Pets;
using VetClinic.Services.Vets;
using VetClinic.Web.Infrastructure;
using VetClinic.Web.Models;

namespace VetClinic.Web.Controllers;

[Authorize]
public class AppointmentsController : Controller
{
    /// <summary>How many days ahead an owner can book.</summary>
    private const int BookingWindowDays = 60;

    private readonly IAppointmentService appointmentService;
    private readonly IPetService petService;
    private readonly IVetService vetService;
    private readonly TimeProvider timeProvider;

    public AppointmentsController(
        IAppointmentService appointmentService,
        IPetService petService,
        IVetService vetService,
        TimeProvider timeProvider)
    {
        this.appointmentService = appointmentService;
        this.petService = petService;
        this.vetService = vetService;
        this.timeProvider = timeProvider;
    }

    private DateOnly Today => DateOnly.FromDateTime(timeProvider.GetLocalNow().DateTime);

    [Authorize(Roles = Roles.Owner)]
    public async Task<IActionResult> Index() =>
        View(await appointmentService.GetForOwnerAsync(User.GetUserId()));

    [Authorize(Roles = Roles.Owner)]
    public async Task<IActionResult> Book(int? petId, int? vetId, DateOnly? date)
    {
        var input = new BookAppointmentInputModel
        {
            PetId = petId ?? 0,
            VeterinarianId = vetId ?? 0,
            Date = ClampDate(date),
        };
        return View(await BuildBookingAsync(input));
    }

    [HttpPost]
    [Authorize(Roles = Roles.Owner)]
    public async Task<IActionResult> Book([Bind(Prefix = "Input")] BookAppointmentInputModel input)
    {
        if (ModelState.IsValid)
        {
            try
            {
                await appointmentService.BookAsync(User.GetUserId(), input);
                TempData[TempDataKeys.Success] = $"Часът е записан за {DisplayText.DateTime(input.StartsAt!.Value)}.";
                return RedirectToAction(nameof(Index));
            }
            catch (BusinessRuleException ex)
            {
                ModelState.AddModelError(string.Empty, ex.Message);
            }
        }

        input.Date = ClampDate(input.Date ?? (input.StartsAt is { } s ? DateOnly.FromDateTime(s) : null));
        return View(await BuildBookingAsync(input));
    }

    [HttpPost]
    [Authorize(Roles = Roles.Owner)]
    public async Task<IActionResult> Cancel(int id)
    {
        try
        {
            await appointmentService.CancelAsync(id, User.GetUserId());
            TempData[TempDataKeys.Success] = "Часът е отменен.";
        }
        catch (BusinessRuleException ex)
        {
            TempData[TempDataKeys.Error] = ex.Message;
        }

        return RedirectToAction(nameof(Index));
    }

    [Authorize(Roles = Roles.Vet)]
    public async Task<IActionResult> Schedule(DateOnly? date)
    {
        var vetId = await vetService.GetIdByUserIdAsync(User.GetUserId());
        if (vetId is null)
        {
            return Forbid();
        }

        var day = date ?? Today;
        return View(new VetScheduleViewModel
        {
            Date = day,
            Appointments = await appointmentService.GetForVetAsync(vetId.Value, day),
        });
    }

    private DateOnly ClampDate(DateOnly? date)
    {
        var day = date ?? Today;
        if (day < Today)
        {
            return Today;
        }

        var last = Today.AddDays(BookingWindowDays);
        return day > last ? last : day;
    }

    private async Task<BookAppointmentViewModel> BuildBookingAsync(BookAppointmentInputModel input)
    {
        var model = new BookAppointmentViewModel
        {
            Input = input,
            Pets = await petService.GetOptionsForOwnerAsync(User.GetUserId()),
            Vets = await vetService.GetOptionsAsync(),
            MinDate = Today,
            MaxDate = Today.AddDays(BookingWindowDays),
        };

        if (input.VeterinarianId > 0 && input.Date is { } day)
        {
            model.FreeSlots = await appointmentService.GetFreeSlotsAsync(input.VeterinarianId, day);
        }

        return model;
    }
}
