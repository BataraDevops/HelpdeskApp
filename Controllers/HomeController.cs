using Microsoft.AspNetCore.Mvc;

namespace HelpdeskApp.Controllers;

public class HomeController : Controller
{
    [IgnoreAntiforgeryToken]
    public IActionResult Error(int? code) => View(code ?? 500);
}
