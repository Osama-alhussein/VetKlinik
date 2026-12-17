using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using VetKlinik.Models;
using VetKlinik.Services.Interfaces;

namespace VetKlinik.Controllers;

public class HomeController : Controller
{
    private readonly IClinicService _clinicService;
    private readonly IVeterinaryServiceCatalog _serviceCatalog;

    public HomeController(IClinicService clinicService, IVeterinaryServiceCatalog serviceCatalog)
    {
        _clinicService = clinicService;
        _serviceCatalog = serviceCatalog;
    }

    public async Task<IActionResult> Index()
    {
        var clinics = await _clinicService.GetAllAsync();
        var activeServices = await _serviceCatalog.GetServicesForUserAsync(null, isAdmin: false, isVeteriner: false);

        ViewData["Clinics"] = clinics;
        ViewData["ActiveServices"] = activeServices.Take(6).ToList();
        return View();
    }

    public IActionResult Privacy()
    {
        return View();
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }
}
