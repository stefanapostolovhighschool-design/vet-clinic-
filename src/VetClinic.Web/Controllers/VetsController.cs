using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VetClinic.Services.Vets;

namespace VetClinic.Web.Controllers;

[AllowAnonymous]
public class VetsController : Controller
{
    private readonly IVetService vetService;

    public VetsController(IVetService vetService)
    {
        this.vetService = vetService;
    }

    public async Task<IActionResult> Index() => View(await vetService.GetAllAsync());
}
