using CRbooru.Extensions;
using CRbooru.Logical;
using CRbooru.Models.ViewModels;
using Microsoft.AspNetCore.Mvc;
using CRbooru.Services;

namespace CRbooru.Controllers;

[Route("media_assets")]
public class MediaAssetController(MediaAssetService service, IWebHostEnvironment webHostEnv) : Controller
{
    private readonly IWebHostEnvironment _webHostEnv = webHostEnv;

    public async Task<IActionResult> Index(int page = 1, int limit = PaginatedViewModel.DEFAULT_PAGE_LIMIT)
    {
        var response = await service.Query()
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
        var mediaAsset = await service.Get(id);
        if (mediaAsset == null) {
            return NotFound();
        }

        return View(mediaAsset);
    }
}
