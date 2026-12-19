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
    private readonly PoolPostService _poolPosts;
    private readonly ArtistCommentaryService _commentaries;
    private readonly PostCreateService _postCreate;

    public PostController(PostService service, UserService users, PoolPostService poolPosts, ArtistCommentaryService commentaries, PostCreateService postCreate)
    {
        _service = service;
        _users = users;
        _poolPosts = poolPosts;
        _commentaries = commentaries;
        _postCreate = postCreate;
    }

    public async Task<IActionResult> Index(string tags = "", int page = 1, int limit = PaginatedViewModel.DEFAULT_PAGE_LIMIT)
    {
        page = Math.Max(1, page);
        List<SearchTerm> parsedQuery;
        try {
            parsedQuery = QueryParser.ParseQuery(tags);
        } catch (QueryParserException exc) {
            ViewData["SearchError"] = exc.Message;
            return View("SearchError");
        }
        
        var (postQuery, queryLimit) = _service.QuerySearch(parsedQuery);
        if (queryLimit != PaginatedViewModel.DEFAULT_PAGE_LIMIT && limit == PaginatedViewModel.DEFAULT_PAGE_LIMIT) {
            limit = queryLimit;
        }

        var response = await postQuery.ToResponsePageAsync(page, limit);

        var relatedTags = response.Items
            .SelectMany(p => p.Tags)
            .GroupBy(t => t.Id)
            .Select(g => new { Tag = g.First(), Count = g.Count() })
            .OrderByDescending(x => x.Count)
            .Take(20)
            .Select(x => x.Tag);

        var model = new PostListViewModel {
            Posts = response.Items,
            SearchQuery = tags,
            RelatedTags = relatedTags,
            PaginationInfo = response.PaginationInfo,
            RouteValues = new() {
                ["tags"] = tags
            }
        };

        return View(model);
    }

    [HttpGet("{id:int}")]
    public async Task<IActionResult> Show(int id, string tags = "")
    {
        var post = await _service.GetFamily(id);
        if (post == null) {
            return NotFound();
        }

        var pools = await _poolPosts.GetPostPools(id);
        var commentary = await _commentaries.ByPost(id);

        PostViewModel model = new(post, pools, commentary, tags);

        return View(model);
    }

    [HttpPost("new")]
    public async Task<IActionResult> Create(NewPostFormModel model)
    {
        var currentUser = await _users.GetCurrentUser(this.User);
        if (currentUser == null) {
            return RedirectToAction("Login", "User");
        }

        var result = await _postCreate.CreateAsync(currentUser, model);
        this.SetResultMessage(result);

        if (result.Status == ServiceStatus.Forbid) {
            return Forbid();
        }
        
        if (result.Status == ServiceStatus.Duplicate) {
            return RedirectToAction("Show", new { id = result.Value!.Id });
        }
        
        if (!result.Success) {
            return RedirectToAction("Show", "Upload", new { id = model.UploadId });
        }
            
        return RedirectToAction("Show", new { id = result.Value!.Id });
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

        var result = await _service.EditAsync(currentUser, post, model);
        this.SetResultMessage(result);
        return RedirectToAction("Show", new { id = post.Id });
    }
}
