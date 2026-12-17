using CRbooru.Logical;
using Microsoft.AspNetCore.Mvc;
using CRbooru.Services;
using CRbooru.Models;
using CRbooru.Models.ViewModels;
using Microsoft.EntityFrameworkCore;

namespace CRbooru.Controllers;

[Route("tags")]
public class TagController : Controller
{
    private readonly TagService _service;

    public TagController(TagService service)
    {
        _service = service;
    }

    public async Task<IActionResult> Index(int page = 1, int limit = PaginatedViewModel.DEFAULT_PAGE_LIMIT)
    {
        var response = await _service.Query()
            .ToResponsePageAsync(page, limit);
        var model = new TagListViewModel {
            Tags = response.Items,
            PaginationInfo = response.PaginationInfo
        };
        return View(model);
    }
}
