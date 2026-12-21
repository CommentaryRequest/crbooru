using CRbooru.Models.ViewModels;
using CRbooru.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CRbooru.Controllers;

[Route("/")]
public class FrontPageController(PostService posts) : Controller
{
    public async Task<IActionResult> Index()
    {
        var model = new FrontPageViewModel {
            PostCount = await posts.Query().CountAsync()
        };
        
        return View(model);
    }
}
