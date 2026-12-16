using CRbooru.Logical;
using Microsoft.AspNetCore.Mvc;
using CRbooru.Services;
using CRbooru.Models;
using CRbooru.Models.FormModels;
using CRbooru.Models.ViewModels;
using Microsoft.EntityFrameworkCore;

namespace CRbooru.Controllers;

[Route("uploads")]
public class UploadController : Controller
{
    private readonly UploadService _service;
    private readonly UserService _users;
    private readonly PostService _posts;

    public UploadController(UploadService service, UserService users, PostService posts)
    {
        _service = service;
        _users = users;
        _posts = posts;
    }
    
    public async Task<IActionResult> Index(int? userId, int page = 1, int limit = IPaginatedViewModel.DEFAULT_PAGE_LIMIT)
    {
        var currentUser = await _users.GetCurrentUser(User);
        if (currentUser == null) {
            return RedirectToAction("Login", "User");
        }

        if (userId == null && !currentUser.IsAdmin()) {
            userId = currentUser.Id;
        }

        if (userId != currentUser.Id && !currentUser.IsAdmin()) {
            return Forbid();
        }

        var query = _service.Query();
        var routeValues = new Dictionary<string, string>();
        if (userId != null) {
            query = query.Where(u => u.Uploader.Id == userId);
            routeValues["userid"] = userId.ToString()!;
        }
        var total = await query.CountAsync();
        var pagination = new PaginationInfo(page, total, limit);
        var uploads = await query.PaginateAsync(pagination);


        var model = new UploadListViewModel {
            Uploads = uploads,
            PaginationInfo = pagination,
            RouteValues = routeValues
        };
        
        return View(model);
    }

    [HttpGet("new")]
    public async Task<IActionResult> ShowCreate()
    {
        var currentUser = await _users.GetCurrentUser(User);
        if (currentUser == null) {
            return RedirectToAction("Login", "User");
        }

        return View("Create");
    }

    [HttpPost("new")]
    public async Task<IActionResult> Create(UploadFormModel model)
    {
        var currentUser = await _users.GetCurrentUser(User);
        if (currentUser == null) {
            return RedirectToAction("Login", "User");
        }

        var upload = await _service.CreateAsync(currentUser, model.Files);
        if (upload.Status == UploadStatus.Success) {
            return RedirectToAction("Show", new { id = upload.Id });
        } else {
            TempData["Error"] = $"Upload failed: {upload.StatusMessage}";
        }
        return View();
    }

    [HttpGet("{id:int}")]
    public async Task<IActionResult> Show(int id)
    {
        var currentUser = await _users.GetCurrentUser(this.User);
        if (currentUser == null) {
            return RedirectToAction("Login", "User");
        }

        var upload = await _service.Get(id);
        if (upload == null) {
            return NotFound();
        }

        if (!currentUser.IsAdmin() && currentUser.Id != upload.Uploader.Id) {
            return Unauthorized();
        }

        if (upload.UploadMediaAssets.Count() == 1) {
            var existingPost = await _posts.ByMediaAsset(upload.UploadMediaAssets[0].MediaAssetId);
            if (existingPost != null) {
                TempData["Information"] = $"Duplicate of post #{existingPost.Id}";
                return RedirectToAction("Show", "Post", new { id = existingPost.Id });
            }

            var viewModel = new UploadViewModel(upload, upload.UploadMediaAssets[0]);
            return View("ShowSingle", viewModel);
        } else if (!upload.UploadMediaAssets.Any()) {
            var viewModel = new UploadViewModel(upload, null);
            return View("ShowSingle", viewModel);
        } else {
            return View("ShowGallery", upload);
        }
    }

    [HttpGet("{uploadId:int}/{mediaAssetId:int}")]
    public async Task<IActionResult> ShowSingle(int uploadId, int mediaAssetId)
    {
        var currentUser = await _users.GetCurrentUser(this.User);
        if (currentUser == null) {
            return RedirectToAction("Login", "User");
        }

        var upload = await _service.Get(uploadId);
        if (upload == null) {
            return NotFound();
        }

        if (!currentUser.IsAdmin() && currentUser.Id != upload.Uploader.Id) {
            return Unauthorized();
        }

        if (!upload.UploadMediaAssets.Any()) {
            return NotFound();
        }

        var uploadMediaAsset = upload.UploadMediaAssets.FirstOrDefault(m => m.Id == mediaAssetId);
        if (uploadMediaAsset == null) {
            return NotFound();
        }

        var existingPost = await _posts.ByMediaAsset(uploadMediaAsset.MediaAssetId);
        if (existingPost != null) {
            TempData["Information"] = $"Duplicate of post #{existingPost.Id}";
            return RedirectToAction("Show", "Post", new { id = existingPost.Id });
        }

        var viewModel = new UploadViewModel(upload, uploadMediaAsset);
        return View("ShowSingle", viewModel);
    }
}
