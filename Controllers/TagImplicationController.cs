using CRbooru.Extensions;
using CRbooru.Logical;
using Microsoft.AspNetCore.Mvc;
using CRbooru.Models.FormModels;
using CRbooru.Models.ViewModels;
using CRbooru.Services;

namespace CRbooru.Controllers;

[Route("/tag_implications")]
public class TagImplicationController(TagImplicationService service, UserService users, PostService posts)
    : Controller
{
    public async Task<IActionResult> Index(int page = 1, int limit = PaginatedViewModel.DEFAULT_PAGE_LIMIT)
    {
        var response = await service.Query()
            .ToResponsePageAsync(page, limit);
        var model = new TagImplicationListViewModel {
            TagImplications = response.Items,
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

        if (!currentUser.IsAdmin()) {
            return Forbid();
        }

        return View();
    }

    [HttpPost("new")]
    public async Task<IActionResult> Create(TagImplicationFormModel form)
    {
        var currentUser = await users.GetCurrentUser(this.User);
        if (currentUser == null) {
            return RedirectToAction("Login", "User");
        }

        if (!currentUser.IsAdmin()) {
            return Forbid();
        }

        form.Antecedent = form.Antecedent.Trim();
        form.Consequent = form.Consequent.Trim();

        if (string.IsNullOrWhiteSpace(form.Antecedent)) {
            TempData["Error"] = "Missing antecedent tag";
            return RedirectToAction("ShowCreate");
        }

        if (string.IsNullOrWhiteSpace(form.Consequent)) {
            TempData["Error"] = "Missing consequent tag";
            return RedirectToAction("ShowCreate");
        }

        var result = await service.AddAsync(form.Antecedent, form.Consequent);
        if (!result.Success) {
            this.SetResultMessage(result);
            return RedirectToAction("ShowCreate");
        }

        await posts.UpdateImplicationsAsync(result.Value!); // TODO this should be handled in a bg job

        TempData["Information"] = $"Implied '{form.Antecedent}' to '{form.Consequent}'";
        return RedirectToAction("Index");
    }

    [HttpPost("remove")]
    public async Task<IActionResult> Remove(int id)
    {
        var currentUser = await users.GetCurrentUser(User);
        if (currentUser == null) {
            return RedirectToAction("Login", "User");
        }

        if (!currentUser.IsAdmin()) {
            return Forbid();
        }

        var implication = await service.GetAsync(id);
        if (implication == null) {
            return BadRequest();
        }
        
        await service.RemoveAsync(implication);

        TempData["Information"] = $"Tag implication '{implication.Antecedent.Name}' -> '{implication.Consequent.Name}' removed";
        return RedirectToAction("Index");
    }
}
