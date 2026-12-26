using CRbooru.Extensions;
using CRbooru.Logical;
using Microsoft.AspNetCore.Mvc;
using CRbooru.Services;
using CRbooru.Models;
using CRbooru.Models.FormModels;
using CRbooru.Models.ViewModels;

namespace CRbooru.Controllers;

[Route("uploads")]
public class UploadController(UploadService service, UserService users, PostService posts)
    : Controller
{
    public async Task<IActionResult> Index(int? userId, bool? isPosted, int page = 1, int limit = PaginatedViewModel.DEFAULT_PAGE_LIMIT)
    {
        var currentUser = await users.GetCurrentUser(User);
        if (currentUser == null) {
            return RedirectToAction("Login", "User");
        }

        if (userId == null && !currentUser.IsAdmin()) {
            userId = currentUser.Id;
        }

        if (userId != currentUser.Id && !currentUser.IsAdmin()) {
            return Forbid();
        }

        var query = service.Query();
        if (userId != null) {
            query = query.Where(u => u.Uploader.Id == userId);
        }

        if (isPosted != null) {
            query = query.Where(u =>
                u.UploadMediaAssets.All(uma => uma.MediaAsset.Post != null) == isPosted.Value);
        }

        var response = await query.ToResponsePageAsync(page, limit);

        var model = new UploadListViewModel {
            Uploads = response.Items,
            PaginationInfo = response.PaginationInfo,
            IsPosted = isPosted,
            UserId = userId
        };
        
        model.SetOptionalRouteValue("userid", userId);
        model.SetOptionalRouteValue("isposted", isPosted);
        
        return View(model);
    }

    [HttpGet("new")]
    public async Task<IActionResult> ShowCreate()
    {
        var currentUser = await users.GetCurrentUser(User);
        if (currentUser == null) {
            return RedirectToAction("Login", "User");
        }

        return View("Create");
    }

    [HttpPost("new")]
    public async Task<IActionResult> Create(UploadFormModel model)
    {
        var currentUser = await users.GetCurrentUser(User);
        if (currentUser == null) {
            return RedirectToAction("Login", "User");
        }

        var upload = await service.CreateAsync(currentUser, model.Files);
        if (upload.Status == UploadStatus.Success) {
            return RedirectToAction("Show", new { id = upload.Id });
        }
        
        TempData["Error"] = $"Upload failed: {upload.StatusMessage}";
        return View();
    }

    [HttpGet("{id:int}")]
    public async Task<IActionResult> Show(int id)
    {
        var currentUser = await users.GetCurrentUser(this.User);
        if (currentUser == null) {
            return RedirectToAction("Login", "User");
        }

        var upload = await service.Get(id);
        if (upload == null) {
            return NotFound();
        }

        if (!currentUser.IsAdmin() && currentUser.Id != upload.Uploader.Id) {
            return Forbid();
        }

        if (upload.UploadMediaAssets.Count == 1) {
            var existingPost = await posts.ByMediaAsset(upload.UploadMediaAssets[0].MediaAssetId);
            if (existingPost != null) {
                TempData["Information"] = $"Duplicate of post #{existingPost.Id}";
                return RedirectToAction("Show", "Post", new { id = existingPost.Id });
            }

            var viewModel = new UploadViewModel(upload, upload.UploadMediaAssets[0]);
            return View("ShowSingle", viewModel);
        }

        if (!upload.UploadMediaAssets.Any()) {
            var viewModel = new UploadViewModel(upload, null);
            return View("ShowSingle", viewModel);
        }

        return View("ShowGallery", upload);
    }

    [HttpGet("{uploadId:int}/{mediaAssetId:int}")]
    public async Task<IActionResult> ShowSingle(int uploadId, int mediaAssetId)
    {
        var currentUser = await users.GetCurrentUser(this.User);
        if (currentUser == null) {
            return RedirectToAction("Login", "User");
        }

        var upload = await service.Get(uploadId);
        if (upload == null) {
            return NotFound();
        }

        if (!currentUser.IsAdmin() && currentUser.Id != upload.Uploader.Id) {
            return Forbid();
        }

        var uploadMediaAsset = upload.UploadMediaAssets.FirstOrDefault(m => m.Id == mediaAssetId);
        if (uploadMediaAsset == null) {
            return NotFound();
        }

        var existingPost = await posts.ByMediaAsset(uploadMediaAsset.MediaAssetId);
        if (existingPost != null) {
            TempData["Information"] = $"Duplicate of post #{existingPost.Id}";
            return RedirectToAction("Show", "Post", new { id = existingPost.Id });
        }

        var viewModel = new UploadViewModel(upload, uploadMediaAsset);
        return View("ShowSingle", viewModel);
    }
}
