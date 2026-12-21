using Microsoft.AspNetCore.Mvc;

namespace CRbooru.Controllers;

[Route("/")]
public class HomeController : Controller
{
    public IActionResult Index()
    {
        return RedirectToAction("Index", "Post");
    }
}
