using CRbooru.Logical;
using Microsoft.AspNetCore.Mvc;
using CRbooru.Models;
using CRbooru.Models.FormModels;
using CRbooru.Models.ViewModels;
using CRbooru.Services;
using Microsoft.EntityFrameworkCore;
using SQLitePCL;

namespace CRbooru.Controllers;

[Route("/tag_implications")]
public class TagImplicationController : Controller
{
    private readonly TagImplicationService _service;
    private readonly UserService _users;
    private readonly PostService _posts;

    public TagImplicationController(TagImplicationService service, UserService users, TagService tags, PostService posts)
    {
        _service = service;
        _users = users;
        _posts = posts;
    }

    public async Task<IActionResult> Index(int page = 1, int limit = PaginatedViewModel.DEFAULT_PAGE_LIMIT)
    {
        var response = await _service.Query()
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
        var currentUser = await _users.GetCurrentUser(this.User);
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
        var currentUser = await _users.GetCurrentUser(this.User);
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

        var result = await _service.AddAsync(form.Antecedent, form.Consequent);
        if (!result.Success) {
            this.SetResultMessage(result);
            return RedirectToAction("ShowCreate");
        }

        await _posts.UpdateImplicationsAsync(result.Value!); // TODO this should be handled in a bg job

        TempData["Information"] = $"Implied '{form.Antecedent}' to '{form.Consequent}'";
        return RedirectToAction("Index");
    }
}
