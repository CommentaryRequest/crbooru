using Microsoft.AspNetCore.Mvc;
using CRbooru.Services;
using CRbooru.Models;
using CRbooru.Logical;
using CRbooru.Models.FormModels;
using CRbooru.Models.ViewModels;
using Microsoft.EntityFrameworkCore;

namespace CRbooru.Controllers;

[Route("posts")]
public class PostController : Controller
{
    private readonly PostService _service;
    private readonly UserService _users;
    private readonly UploadService _uploads;
    private readonly MediaAssetService _mediaAssets;
    private readonly UploadMediaAssetService _uploadMediaAssets;
    private readonly PoolPostService _poolPosts;
    private readonly ArtistCommentaryService _commentaries;

    public PostController(PostService service, UserService users, UploadService uploads, MediaAssetService mediaAssets, UploadMediaAssetService uploadMediaAssets, PoolPostService poolPosts, ArtistCommentaryService commentaries)
    {
        _service = service;
        _users = users;
        _uploads = uploads;
        _mediaAssets = mediaAssets;
        _uploadMediaAssets = uploadMediaAssets;
        _poolPosts = poolPosts;
        _commentaries = commentaries;
    }

    public async Task<IActionResult> Index(string tags = "", int page = 1, int limit = IPaginatedViewModel.DEFAULT_PAGE_LIMIT)
    {
        page = Math.Max(1, page);
        List<Post> posts;
        PaginationInfo pagination;
        try {
            var parsedQuery = QueryParser.ParseQuery(tags);
            var (postQuery, queryLimit) = _service.QuerySearch(parsedQuery);
            if (queryLimit != IPaginatedViewModel.DEFAULT_PAGE_LIMIT && limit == IPaginatedViewModel.DEFAULT_PAGE_LIMIT) {
                limit = queryLimit;
            }

            var total = await postQuery.CountAsync();
            pagination = new(page, total, limit);
            posts = await postQuery.PaginateAsync(pagination);
        } catch (QueryParserException exc) {
            ViewData["SearchError"] = exc.Message;
            return View("SearchError");
        }

        var relatedTags = posts
            .SelectMany(p => p.Tags)
            .GroupBy(t => t.Id)
            .Select(g => new { Tag = g.First(), Count = g.Count() })
            .OrderByDescending(x => x.Count)
            .Take(20)
            .Select(x => x.Tag);

        var model = new PostListViewModel {
            Posts = posts,
            SearchQuery = tags,
            RelatedTags = relatedTags,
            PaginationInfo = pagination,
            RouteValues = new() {
                ["tags"] = tags
            }
        };
        
        return View(model);
    }

    [HttpGet("{id:int}")]
    public async Task<IActionResult> Show(int id)
    {
        var post = await _service.GetFamily(id);
        if (post == null) {
            return NotFound();
        }

        var pools = await _poolPosts.GetPostPools(id);
        var commentary = await _commentaries.ByPost(id);

        PostViewModel model = new(post, pools, commentary);

        return View(model);
    }

    [HttpPost("new")]
    public async Task<IActionResult> Create(NewPostFormModel model)
    {
        var currentUser = await _users.GetCurrentUser(this.User);
        if (currentUser == null) {
            return RedirectToAction("Login", "User");
        }

        // Check if the upload exists and the user can access it
        var upload = await _uploads.Get(model.UploadId);
        if (upload == null) {
            return BadRequest($"Upload {model.UploadId} does not exist");
        }
        if (!currentUser.IsAdmin() && upload.Uploader.Id != currentUser.Id) {
            return Unauthorized();
        }

        // Check if the asset exists
        var uma = await _uploadMediaAssets.Get(model.UploadMediaAssetId);
        if (uma == null) {
            return BadRequest($"Upload media asset {model.UploadMediaAssetId} does not exist");
        }

        // Check if this asset has already been uploaded
        var existingPost = await _service.ByMediaAsset(uma.MediaAssetId);
        if (existingPost != null) {
            TempData["Information"] = $"Duplicate of post #{existingPost.Id}";
            return RedirectToAction("Show", new { id = existingPost.Id });
        }

        // Validate tags
        foreach (var tag in TagParser.SplitTags(model.TagString)) {
            try {
                TagParser.ValidateTagName(tag);
            } catch (TagValidationException exc) {
                TempData["Error"] = $"Tag validation failed: {exc.Message}";
                return RedirectToAction("Show", "Upload", new { id = upload.Id });
            }
        }
        
        // Create the post
        try {
            var post = await _service.CreateAsync(currentUser, model);
            
            // Add a commentary to the post, if present
            if (model.HasCommentary()) {
                await _commentaries.CreateOrUpdateAsync(currentUser, post.Id, model.OriginalTitle, model.OriginalDescription, model.TranslatedTitle, model.TranslatedDescription);
            }
            
            return RedirectToAction("Show", new { id = post.Id });
        } catch (Exception exc) {
            TempData["Error"] = exc.Message;
            // TODO properly log shit
            Console.WriteLine($"error posting: {exc}");
            return RedirectToAction("Show", "Upload", new { id = upload.Id });
        }
    }

    [HttpPost("edit")]
    public async Task<IActionResult> Edit(PostFormModel model)
    {
        var currentUser = await _users.GetCurrentUser(this.User);
        if (currentUser == null) {
            return RedirectToAction("Login", "User");
        }

        var post = await _service.Get(model.PostId);
        if (post == null) {
            return NotFound();
        }

        try {
            await _service.EditAsync(currentUser, post, model);
        } catch (TagValidationException exc) {
            TempData["Error"] = $"Tag validation failed: {exc.Message}";
        }
        return RedirectToAction("Show", new { id = post.Id });
    }
}
