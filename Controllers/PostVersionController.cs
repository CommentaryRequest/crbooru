using CRbooru.Logical;
using CRbooru.Models;
using CRbooru.Models.ViewModels;
using Microsoft.AspNetCore.Mvc;
using CRbooru.Services;
using Microsoft.EntityFrameworkCore;

namespace CRbooru.Controllers;

[Route("post_versions")]
public class PostVersionController : Controller
{
    private readonly PostVersionService _service;
    private readonly UserService _users;

    public PostVersionController(PostVersionService service, UserService users)
    {
        _service = service;
        _users = users;
    }

    public async Task<IActionResult> Index(int? postId, int? userId, int page = 1, int limit = PaginatedViewModel.DEFAULT_PAGE_LIMIT)
    {
        var response = await _service.Query(postId, userId)
            .ToResponsePageAsync(page, limit);

        var model = new PostVersionListViewModel {
            Versions = response.Items,
            PostId = postId,
            User = userId == null ? null : response.Items[0].User,
            PaginationInfo = response.PaginationInfo
        };
        
        model.SetOptionalRouteValue("postid", postId);
        model.SetOptionalRouteValue("userid", userId);
        
        return View(model);
    }

    [Route("{id:int}/undo")]
    public async Task<IActionResult> Undo(int id)
    {
        var currentUser = await _users.GetCurrentUser(this.User);
        if (currentUser == null) {
            return RedirectToAction("Login", "User");
        }

        var postVersion = await _service.Get(id);
        if (postVersion == null) {
            return NotFound();
        }
        await _service.Undo(currentUser, postVersion);
        TempData["Information"] = $"Post version {postVersion.PostId}.{postVersion.Number} undone";
        return RedirectToAction("Index", new {postVersion.PostId});
    }
}
