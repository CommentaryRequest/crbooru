using CRbooru.Extensions;
using CRbooru.Logical;
using Microsoft.AspNetCore.Mvc;
using CRbooru.Services;
using CRbooru.Models.FormModels;
using CRbooru.Models.ViewModels;

namespace CRbooru.Controllers;

[Route("pools")]
public class PoolController(PoolService service, UserService users) : Controller
{
    public async Task<IActionResult> Index(int page = 1, int limit = PaginatedViewModel.DEFAULT_PAGE_LIMIT)
    {
        var response = await service.Query()
            .ToResponsePageAsync(page, limit);
        var model = new PoolListViewModel {
            Pools = response.Items,
            PaginationInfo = response.PaginationInfo
        };
        return View(model);
    }

    [Route("new")]
    public async Task<IActionResult> ShowCreate()
    {
        var currentUser = await users.GetCurrentUser(this.User);
        if (currentUser == null) {
            return RedirectToAction("Login", "User");
        }

        return View();
    }

    [HttpPost("new")]
    public async Task<IActionResult> Create(PoolFormModel model)
    {
        var currentUser = await users.GetCurrentUser(this.User);
        if (currentUser == null) {
            return RedirectToAction("Login", "User");
        }

        var pool = await service.CreateAsync(currentUser, model);

        TempData["Information"] = "Pool created";
        return RedirectToAction("Show", new { id = pool.Id });
    }

    [Route("{id:int}")]
    public async Task<IActionResult> Show(int id)
    {
        var pool = await service.GetAsync(id);
        if (pool == null) {
            return NotFound();
        }

        var posts = await service.GetPostsAsync(pool);
        var viewModel = new PoolViewModel(pool, posts);

        return View(viewModel);
    }

    [Route("{id:int}/edit")]
    public async Task<IActionResult> ShowEdit(int id)
    {
        var currentUser = await users.GetCurrentUser(this.User);
        if (currentUser == null) {
            return RedirectToAction("Login", "User");
        }

        var pool = await service.GetAsync(id);
        if (pool == null) {
            return NotFound();
        }

        return View(pool);
    }

    [HttpPost("{id:int}/edit")]
    public async Task<IActionResult> Edit(int id, PoolFormModel form)
    {
        var currentUser = await users.GetCurrentUser(this.User);
        if (currentUser == null) {
            return RedirectToAction("Login", "User");
        }

        var pool = await service.GetAsync(id);
        if (pool == null) {
            return NotFound();
        }

        await service.UpdateAsync(currentUser, pool, form);
        TempData["Information"] = "Pool updated";
        return RedirectToAction("Show", new { id = id });
    }
}
