using CRbooru.Logical;
using CRbooru.Models;
using CRbooru.Models.ViewModels;
using Microsoft.AspNetCore.Mvc;
using CRbooru.Services;
using Microsoft.EntityFrameworkCore;

namespace CRbooru.Controllers;

[Route("media_assets")]
public class MediaAssetController : Controller
{
    private readonly MediaAssetService _service;
    private readonly IWebHostEnvironment _webHostEnv;

    public MediaAssetController(MediaAssetService service, IWebHostEnvironment webHostEnv)
    {
        _service = service;
        _webHostEnv = webHostEnv;
    }

    public async Task<IActionResult> Index(int page = 1, int limit = PaginatedViewModel.DEFAULT_PAGE_LIMIT)
    {
        var response = await _service.Query()
            .ToResponsePageAsync(page, limit);
        var model = new MediaAssetListViewModel {
            MediaAssets = response.Items,
            PaginationInfo = response.PaginationInfo
        };
        return View(model);
    }

    [HttpGet("{id:int}")]
    public async Task<IActionResult> Show(int id)
    {
        var mediaAsset = await _service.Get(id);
        if (mediaAsset == null) {
            return NotFound();
        }

        return View(mediaAsset);
    }
}
